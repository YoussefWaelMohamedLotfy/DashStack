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
}
