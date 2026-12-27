using Bunit;

using DashStack.Blazor.Features.OrderLists;
using DashStack.Blazor.Features.OrderLists.Services;

using Microsoft.Extensions.DependencyInjection;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class OrderListsPageTests
{
    [Test]
    public async Task RendersFirstPageWithColumnsStatusBadgesAndPagination()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IOrdersService, MockOrdersService>();

        var cut = context.Render<OrderListsPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Order Lists");
        await Assert.That(cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ToArray())
            .IsEquivalentTo(["ID", "NAME", "ADDRESS", "DATE", "TYPE", "STATUS"], CollectionOrdering.Matching);
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(9);
        await Assert.That(cut.Markup).Contains("Christine Brooks");
        await Assert.That(cut.Markup).Contains("Completed");
        await Assert.That(cut.Markup).Contains("Processing");
        await Assert.That(cut.Markup).Contains("Rejected");
        await Assert.That(cut.Markup).Contains("On Hold");
        await Assert.That(cut.Markup).Contains("In Transit");
        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 1-9 of 27");
        await Assert.That(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled")).IsTrue();
        await Assert.That(cut.Find("button[aria-label='Next page']").HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task PaginationMovesBetweenPages()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IOrdersService, MockOrdersService>();

        var cut = context.Render<OrderListsPage>();

        await cut.Find("button[aria-label='Next page']").ClickAsync(new());

        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 10-18 of 27");
        await Assert.That(cut.Markup).Contains("00010");
        await Assert.That(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled")).IsFalse();

        await cut.Find("button[aria-label='Previous page']").ClickAsync(new());

        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 1-9 of 27");
        await Assert.That(cut.Markup).Contains("00001");
    }

    [Test]
    public async Task FilteringByStatusTypeAndDateUpdatesRowsAndResetRestoresAll()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IOrdersService, MockOrdersService>();

        var cut = context.Render<OrderListsPage>();

        await cut.Find("select[aria-label='Filter by order status']").ChangeAsync(new() { Value = "Rejected" });
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(3);
        await Assert.That(cut.Markup).Contains("Darrell Caldwell");

        await cut.Find("select[aria-label='Filter by date']").ChangeAsync(new() { Value = "2026-11-23" });
        await cut.Find("select[aria-label='Filter by order type']").ChangeAsync(new() { Value = "Medicine" });
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(1);
        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 1-1 of 1");

        await cut.Find("button[aria-label='Reset filters']").ClickAsync(new());
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(9);
        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 1-9 of 27");
    }

    [Test]
    public async Task ShowsEmptyStateWhenFiltersMatchNoOrders()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IOrdersService, MockOrdersService>();

        var cut = context.Render<OrderListsPage>();

        await cut.Find("select[aria-label='Filter by date']").ChangeAsync(new() { Value = "2026-01-09" });
        await cut.Find("select[aria-label='Filter by order status']").ChangeAsync(new() { Value = "Rejected" });

        await Assert.That(cut.Markup).Contains("No orders match the selected filters.");
        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 0-0 of 0");
        await Assert.That(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled")).IsTrue();
        await Assert.That(cut.Find("button[aria-label='Next page']").HasAttribute("disabled")).IsTrue();
    }

    [Test]
    [Arguments("999")]
    [Arguments("-1")]
    public async Task UndefinedNumericStatusValueFallsBackToAllOrders(string rawStatus)
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IOrdersService, MockOrdersService>();

        var cut = context.Render<OrderListsPage>();

        await cut.Find("select[aria-label='Filter by order status']").ChangeAsync(new() { Value = "Rejected" });
        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 1-3 of 3");

        await cut.Find("select[aria-label='Filter by order status']").ChangeAsync(new() { Value = rawStatus });

        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(9);
        await Assert.That(cut.Find(".ds-pagination-summary").TextContent.Trim()).IsEqualTo("Showing 1-9 of 27");
    }
}
