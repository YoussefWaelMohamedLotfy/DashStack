using DashStack.Blazor.Features.OrderLists.Models;
using DashStack.Blazor.Features.OrderLists.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockOrdersServiceTests
{
    [Test]
    public async Task GetAvailableStatusesReturnsAllFiveStatusesInOrder()
    {
        MockOrdersService service = new();

        IReadOnlyList<OrderStatus> statuses = service.GetAvailableStatuses();

        await Assert.That(statuses).IsEquivalentTo(
            [
                OrderStatus.Completed,
                OrderStatus.Processing,
                OrderStatus.Rejected,
                OrderStatus.OnHold,
                OrderStatus.InTransit,
            ],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetOrdersAsyncReturnsFirstPageOfNineOrdersByDefault()
    {
        MockOrdersService service = new();

        var result = await service.GetOrdersAsync(new OrderFilterCriteria());

        await Assert.That(result.TotalCount).IsEqualTo(27);
        await Assert.That(result.Page).IsEqualTo(1);
        await Assert.That(result.PageSize).IsEqualTo(9);
        await Assert.That(result.TotalPages).IsEqualTo(3);
        await Assert.That(result.StartIndex).IsEqualTo(1);
        await Assert.That(result.EndIndex).IsEqualTo(9);
        await Assert.That(result.HasPreviousPage).IsFalse();
        await Assert.That(result.HasNextPage).IsTrue();
        await Assert.That(result.Items.Count).IsEqualTo(9);
        await Assert.That(result.Items[0].Id).IsEqualTo("00001");
        await Assert.That(result.Items[0].CustomerName).IsEqualTo("Christine Brooks");
        await Assert.That(result.Items[8].Id).IsEqualTo("00009");
        await Assert.That(result.Items[8].Status).IsEqualTo(OrderStatus.InTransit);
    }

    [Test]
    public async Task GetOrdersAsyncFiltersByDateTypeAndStatus()
    {
        MockOrdersService service = new();

        var byDate = await service.GetOrdersAsync(new OrderFilterCriteria(Date: new DateOnly(2026, 9, 4)));
        await Assert.That(byDate.TotalCount).IsEqualTo(3);

        var byType = await service.GetOrdersAsync(new OrderFilterCriteria(OrderType: "Medicine"));
        await Assert.That(byType.TotalCount).IsGreaterThan(0);
        await Assert.That(byType.Items.All(order => order.OrderType == "Medicine")).IsTrue();

        var byStatus = await service.GetOrdersAsync(new OrderFilterCriteria(Status: OrderStatus.Completed));
        await Assert.That(byStatus.TotalCount).IsGreaterThan(0);
        await Assert.That(byStatus.Items.All(order => order.Status == OrderStatus.Completed)).IsTrue();

        var combined = await service.GetOrdersAsync(new OrderFilterCriteria(
            Date: new DateOnly(2026, 9, 4),
            OrderType: "Electric",
            Status: OrderStatus.Completed));
        await Assert.That(combined.TotalCount).IsEqualTo(1);
        await Assert.That(combined.Items[0].Id).IsEqualTo("00001");
    }

    [Test]
    public async Task GetOrdersAsyncClampsOutOfRangePages()
    {
        MockOrdersService service = new();

        var low = await service.GetOrdersAsync(new OrderFilterCriteria(Page: -2, PageSize: 9));
        var high = await service.GetOrdersAsync(new OrderFilterCriteria(Page: 99, PageSize: 9));

        await Assert.That(low.Page).IsEqualTo(1);
        await Assert.That(high.Page).IsEqualTo(3);
        await Assert.That(high.StartIndex).IsEqualTo(19);
        await Assert.That(high.EndIndex).IsEqualTo(27);
        await Assert.That(high.HasNextPage).IsFalse();
    }

    [Test]
    public async Task GetOrdersAsyncReturnsEmptyIndicesWhenNoMatchesExist()
    {
        MockOrdersService service = new();

        var result = await service.GetOrdersAsync(new OrderFilterCriteria(
            Date: new DateOnly(2026, 1, 1),
            OrderType: "Unknown"));

        await Assert.That(result.TotalCount).IsEqualTo(0);
        await Assert.That(result.Items.Count).IsEqualTo(0);
        await Assert.That(result.StartIndex).IsEqualTo(0);
        await Assert.That(result.EndIndex).IsEqualTo(0);
        await Assert.That(result.TotalPages).IsEqualTo(1);
        await Assert.That(result.HasPreviousPage).IsFalse();
        await Assert.That(result.HasNextPage).IsFalse();
    }

    [Test]
    public async Task GetOrdersAsyncHonorsCancelledToken()
    {
        MockOrdersService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetOrdersAsync(new OrderFilterCriteria(), cts.Token))
            .Throws<OperationCanceledException>();
    }
}
