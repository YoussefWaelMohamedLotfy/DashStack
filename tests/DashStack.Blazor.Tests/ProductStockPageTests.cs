using Bunit;

using DashStack.Blazor.Features.ProductStock;
using DashStack.Blazor.Features.ProductStock.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class ProductStockPageTests
{
    [Test]
    public async Task LoadsFirstPageWithSummaryAndNineRows()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Product Stock");
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(9);
        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 1-09 of 78");
        await Assert.That(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled")).IsTrue();
        await Assert.That(cut.Find("button[aria-label='Next page']").HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task SearchFiltersDisplayedRows()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("input[aria-label='Search product name']").InputAsync(new() { Value = "Camera" });

        await Assert.That(cut.Markup).Contains("Camera");
        await Assert.That(cut.FindAll("tbody tr").Count).IsGreaterThan(0);
        await Assert.That(cut.Markup).DoesNotContain("MacBook Pro 14\"");
    }

    [Test]
    public async Task SearchWithNoMatchesShowsEmptyState()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("input[aria-label='Search product name']").InputAsync(new() { Value = "NonExistentProductXYZ" });

        await Assert.That(cut.Markup).Contains("No products match your search.");
        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 0 of 0");
    }

    [Test]
    public async Task PaginationMovesBetweenPages()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Next page']").ClickAsync();

        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 10-18 of 78");
        await Assert.That(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled")).IsFalse();

        await cut.Find("button[aria-label='Previous page']").ClickAsync();

        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 1-09 of 78");
    }

    [Test]
    public async Task EditModalUpdatesStockItem()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("#stock-edit-name").ChangeAsync(new() { Value = "Apple Watch Ultra 2" });
        await cut.Find("#stock-edit-piece").ChangeAsync(new() { Value = "120" });
        await cut.Find("button.ds-stock-btn-primary").ClickAsync();

        await Assert.That(cut.Markup).Contains("Apple Watch Ultra 2");
        await Assert.That(cut.Markup).Contains("120");
    }

    [Test]
    public async Task DeleteModalRemovesRowAndUpdatesSummary()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        await cut.Find("button.ds-stock-btn-danger").ClickAsync();

        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 1-09 of 77");
        await Assert.That(cut.Markup).DoesNotContain(">Apple Watch Series 4<");
    }
}
