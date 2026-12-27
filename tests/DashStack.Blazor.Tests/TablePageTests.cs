using Bunit;

using DashStack.Blazor.Features.Table.Overview;
using DashStack.Blazor.Features.Table.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class TablePageTests
{
    [Test]
    public async Task LoadsOrderListAndProductStockSectionsOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITableShowcaseService, MockTableShowcaseService>();

        var cut = context.Render<TablePage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Table");
        await Assert.That(cut.FindAll("section").Count).IsEqualTo(2);
        await Assert.That(cut.Markup).Contains("Order List");
        await Assert.That(cut.Markup).Contains("Product Stock");
        await Assert.That(cut.Markup).Contains("Christine Brooks");
        await Assert.That(cut.Markup).Contains("Apple Watch Series 4");
    }

    [Test]
    public async Task ConfirmingProductDeleteRemovesRowAndDisplaysFeedback()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITableShowcaseService, MockTableShowcaseService>();

        var cut = context.Render<TablePage>();

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        await cut.Find("button[aria-label='Confirm delete Apple Watch Series 4']").ClickAsync();

        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Deleted \"Apple Watch Series 4\"");
        await Assert.That(cut.FindAll("button[aria-label='Delete Apple Watch Series 4']").Count).IsEqualTo(0);
    }
}
