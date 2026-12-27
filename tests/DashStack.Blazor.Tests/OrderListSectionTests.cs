using Bunit;

using DashStack.Blazor.Features.Table.Models;
using DashStack.Blazor.Features.Table.Overview;

namespace DashStack.Blazor.Tests;

public sealed class OrderListSectionTests
{
    private static IReadOnlyList<OrderListRow> CreateOrders() =>
    [
        new("00001", "Christine Brooks", "089 Kutch Green Apt. 448", "04 Sep 2019", "Electric", OrderStatus.Completed),
        new("00002", "Rosie Pearson", "979 Immanuel Ferry Suite 526", "28 May 2019", "Book", OrderStatus.Processing),
        new("00003", "Darrell Caldwell", "8587 Frida Ports", "23 Nov 2019", "Medicine", OrderStatus.Rejected),
        new("00004", "Alfred Murray", "543 Weinmann Mountain", "15 Aug 2019", "Medicine", OrderStatus.OnHold),
        new("00005", "Maggie Sullivan", "New Scottieberg", "21 Dec 2019", "Watch", OrderStatus.InTransit),
    ];

    [Test]
    public async Task RendersAllOrderStatusesWithSoftPillClasses()
    {
        await using BunitContext context = new();

        var cut = context.Render<OrderListSection>(parameters => parameters
            .Add(p => p.Orders, CreateOrders()));

        var rows = cut.FindAll("tbody tr");
        await Assert.That(rows.Count).IsEqualTo(5);
        await Assert.That(rows[0].QuerySelector(".ds-order-pill")?.ClassList).Contains("ds-order-completed");
        await Assert.That(rows[1].QuerySelector(".ds-order-pill")?.ClassList).Contains("ds-order-processing");
        await Assert.That(rows[2].QuerySelector(".ds-order-pill")?.ClassList).Contains("ds-order-rejected");
        await Assert.That(rows[3].QuerySelector(".ds-order-pill")?.ClassList).Contains("ds-order-onhold");
        await Assert.That(rows[4].QuerySelector(".ds-order-pill")?.ClassList).Contains("ds-order-intransit");
    }

    [Test]
    public async Task FiltersOrdersBySearchQueryAndStatus()
    {
        await using BunitContext context = new();

        var cut = context.Render<OrderListSection>(parameters => parameters
            .Add(p => p.Orders, CreateOrders()));

        await cut.Find("input[aria-label='Search orders']").InputAsync(new() { Value = "Christine" });
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(1);
        await Assert.That(cut.Find("tbody").TextContent).Contains("00001");

        await cut.Find("input[aria-label='Search orders']").InputAsync(new() { Value = "sep 2019" });
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(1);
        await Assert.That(cut.Find("tbody").TextContent).Contains("00001");

        await cut.Find("input[aria-label='Search orders']").InputAsync(new() { Value = string.Empty });
        await cut.Find("select[aria-label='Filter orders by status']").ChangeAsync(new() { Value = "OnHold" });
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(1);
        await Assert.That(cut.Find("tbody").TextContent).Contains("Alfred Murray");
    }

    [Test]
    [Arguments("Unknown")]
    [Arguments("99")]
    public async Task RejectsUnknownAndOutOfRangeStatusFilterValues(string filterValue)
    {
        await using BunitContext context = new();

        var cut = context.Render<OrderListSection>(parameters => parameters
            .Add(p => p.Orders, CreateOrders()));

        await cut.Find("select[aria-label='Filter orders by status']").ChangeAsync(new() { Value = filterValue });

        await Assert.That(cut.Find("tbody").TextContent).Contains("No orders match your current search or filter.");
    }
}
