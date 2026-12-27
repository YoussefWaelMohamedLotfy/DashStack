using DashStack.Blazor.Features.OrderLists.Models;

namespace DashStack.Blazor.Features.OrderLists.Services;

public interface IOrdersService
{
    IReadOnlyList<DateOnly> GetAvailableDates();

    IReadOnlyList<string> GetAvailableOrderTypes();

    IReadOnlyList<OrderStatus> GetAvailableStatuses();

    Task<PagedOrdersResult> GetOrdersAsync(
        OrderFilterCriteria criteria,
        CancellationToken cancellationToken = default);
}
