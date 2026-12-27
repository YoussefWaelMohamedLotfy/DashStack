namespace DashStack.Blazor.Features.OrderLists.Models;

public enum OrderStatus
{
    Completed,
    Processing,
    Rejected,
    OnHold,
    InTransit,
}

public sealed record OrderItem(
    string Id,
    string CustomerName,
    string Address,
    DateOnly OrderDate,
    string OrderType,
    OrderStatus Status);

public sealed record OrderFilterCriteria(
    DateOnly? Date = null,
    string? OrderType = null,
    OrderStatus? Status = null,
    int Page = 1,
    int PageSize = 9);

public sealed record PagedOrdersResult(
    IReadOnlyList<OrderItem> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));

    public int StartIndex => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;

    public int EndIndex => TotalCount == 0 ? 0 : Math.Min(Page * PageSize, TotalCount);

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}
