using Bunit;

using DashStack.Blazor.Features.Table.Models;
using DashStack.Blazor.Features.Table.Overview;

namespace DashStack.Blazor.Tests;

public sealed class ProductStockSectionTests
{
    private static IReadOnlyList<ProductStockRow> CreateProducts() =>
    [
        new(
            "PRD-001",
            "Apple Watch Series 4",
            "bi-smartwatch",
            "Digital Product",
            690m,
            63,
            [new("Black", "#1F2429"), new("Coral", "#F19A8E")]),
        new(
            "PRD-002",
            "Women's Dress",
            "bi-bag-heart",
            "Fashion",
            640m,
            635,
            [new("Navy", "#1E2A4A")]),
    ];

    [Test]
    public async Task RendersProductsSwatchesAndFiltersBySearch()
    {
        await using BunitContext context = new();

        var cut = context.Render<ProductStockSection>(parameters => parameters
            .Add(p => p.Products, CreateProducts()));

        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(2);
        await Assert.That(cut.FindAll(".ds-color-swatch").Count).IsEqualTo(3);

        await cut.Find("input[aria-label='Search products']").InputAsync(new() { Value = "Fashion" });
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(1);
        await Assert.That(cut.Find("tbody").TextContent).Contains("Women's Dress");
    }

    [Test]
    public async Task ShowsDeleteConfirmationAndFeedbackBannerOnConfirm()
    {
        await using BunitContext context = new();
        string? deletedId = null;

        var cut = context.Render<ProductStockSection>(parameters => parameters
            .Add(p => p.Products, CreateProducts())
            .Add(p => p.OnDeleteProduct, id =>
            {
                deletedId = id;
                return Task.FromResult(true);
            }));

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        await cut.Find("button[aria-label='Confirm delete Apple Watch Series 4']").ClickAsync();

        await Assert.That(deletedId).IsEqualTo("PRD-001");
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Apple Watch Series 4");
    }

    [Test]
    public async Task InlineEditInvokesUpdateCallbackAndShowsFeedback()
    {
        await using BunitContext context = new();
        ProductUpdateRequest? saved = null;

        var cut = context.Render<ProductStockSection>(parameters => parameters
            .Add(p => p.Products, CreateProducts())
            .Add(p => p.OnUpdateProduct, request =>
            {
                saved = request;
                return Task.FromResult(true);
            }));

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("input[aria-label='Edit product price']").ChangeAsync(new() { Value = "725.50" });
        await cut.Find("button[aria-label='Save Apple Watch Series 4']").ClickAsync();

        await Assert.That(saved).IsNotNull();
        await Assert.That(saved!.ProductId).IsEqualTo("PRD-001");
        await Assert.That(saved.Price).IsEqualTo(725.50m);
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Updated");
    }

    [Test]
    public async Task InlineEditValidationShowsAlertAndMarksInvalidInputs()
    {
        await using BunitContext context = new();
        bool updateCalled = false;

        var cut = context.Render<ProductStockSection>(parameters => parameters
            .Add(p => p.Products, CreateProducts())
            .Add(p => p.OnUpdateProduct, _ =>
            {
                updateCalled = true;
                return Task.FromResult(true);
            }));

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("input[aria-label='Edit product name']").ChangeAsync(new() { Value = "   " });
        await cut.Find("input[aria-label='Edit product price']").ChangeAsync(new() { Value = "-1" });
        await cut.Find("input[aria-label='Edit product pieces']").ChangeAsync(new() { Value = "-5" });
        await cut.Find("button[aria-label='Save Apple Watch Series 4']").ClickAsync();

        await Assert.That(updateCalled).IsFalse();
        await Assert.That(cut.Find("[role='alert']").TextContent).Contains("Cannot save product");
        await Assert.That(cut.Find("input[aria-label='Edit product name']").GetAttribute("aria-invalid")).IsEqualTo("true");
        await Assert.That(cut.Find("input[aria-label='Edit product price']").GetAttribute("aria-invalid")).IsEqualTo("true");
        await Assert.That(cut.Find("input[aria-label='Edit product pieces']").GetAttribute("aria-invalid")).IsEqualTo("true");
    }

    [Test]
    public async Task FailedUpdateAndDeleteShowErrorFeedbackAndClearPriorSuccess()
    {
        await using BunitContext context = new();
        bool shouldSucceed = true;

        var cut = context.Render<ProductStockSection>(parameters => parameters
            .Add(p => p.Products, CreateProducts())
            .Add(p => p.OnUpdateProduct, _ => Task.FromResult(shouldSucceed))
            .Add(p => p.OnDeleteProduct, _ => Task.FromResult(shouldSucceed)));

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("button[aria-label='Save Apple Watch Series 4']").ClickAsync();
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Updated");

        shouldSucceed = false;
        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("button[aria-label='Save Apple Watch Series 4']").ClickAsync();
        await Assert.That(cut.FindAll("[role='status']").Count).IsEqualTo(0);
        await Assert.That(cut.Find("[role='alert']").TextContent).Contains("Failed to update");

        await cut.Find("button[aria-label=\"Delete Women's Dress\"]").ClickAsync();
        await cut.Find("button[aria-label=\"Confirm delete Women's Dress\"]").ClickAsync();
        await Assert.That(cut.Find("[role='alert']").TextContent).Contains("Failed to delete");
    }

    [Test]
    public async Task SaveEditDisablesControlsAndPreventsDuplicateSubmissionWhileInFlight()
    {
        await using BunitContext context = new();
        int calls = 0;
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var cut = context.Render<ProductStockSection>(parameters => parameters
            .Add(p => p.Products, CreateProducts())
            .Add(p => p.OnUpdateProduct, _ =>
            {
                Interlocked.Increment(ref calls);
                return tcs.Task;
            }));

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        var saveButton = cut.Find("button[aria-label='Save Apple Watch Series 4']");

        var firstSaveTask = saveButton.ClickAsync();
        await Assert.That(cut.Find("button[aria-label='Save Apple Watch Series 4']").HasAttribute("disabled")).IsTrue();
        await Assert.That(cut.Find("button[aria-label='Cancel editing Apple Watch Series 4']").HasAttribute("disabled")).IsTrue();

        await cut.Find("button[aria-label='Save Apple Watch Series 4']").ClickAsync();
        tcs.SetResult(true);
        await firstSaveTask;

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Updated");
    }
}
