using DashStack.Blazor.Features.OrderLists.Models;

namespace DashStack.Blazor.Features.OrderLists.Services;

public sealed class MockOrdersService : IOrdersService
{
    private static readonly OrderStatus[] Statuses =
    [
        OrderStatus.Completed,
        OrderStatus.Processing,
        OrderStatus.Rejected,
        OrderStatus.OnHold,
        OrderStatus.InTransit,
    ];

    private static readonly OrderItem[] Orders =
    [
        new("00001", "Christine Brooks", "089 Kutch Green Apt. 448", new(2026, 9, 4), "Electric", OrderStatus.Completed),
        new("00002", "Rosie Pearson", "979 Immanuel Ferry Suite 526", new(2026, 5, 28), "Book", OrderStatus.Processing),
        new("00003", "Darrell Caldwell", "8587 Frida Ports", new(2026, 11, 23), "Medicine", OrderStatus.Rejected),
        new("00004", "Gilbert Johnston", "768 Destiny Lake Suite 600", new(2026, 2, 5), "Mobile", OrderStatus.Completed),
        new("00005", "Alan Cain", "042 Mylene Throughway", new(2026, 7, 29), "Watch", OrderStatus.Processing),
        new("00006", "Alfred Murray", "543 Weimann Mountain", new(2026, 8, 15), "Medicine", OrderStatus.Completed),
        new("00007", "Maggie Sullivan", "New Scottieberg", new(2026, 12, 21), "Watch", OrderStatus.Processing),
        new("00008", "Rosie Todd", "New Jon", new(2026, 4, 30), "Medicine", OrderStatus.OnHold),
        new("00009", "Dollie Hines", "124 Lyla Forge Suite 975", new(2026, 1, 9), "Book", OrderStatus.InTransit),
        new("00010", "Samuel Ortega", "312 Maple Grove Ave", new(2026, 9, 4), "Mobile", OrderStatus.Completed),
        new("00011", "Elena Novak", "741 Oakwood Terrace", new(2026, 5, 28), "Electric", OrderStatus.InTransit),
        new("00012", "Marcus Chen", "502 Riverview Blvd", new(2026, 11, 23), "Watch", OrderStatus.OnHold),
        new("00013", "Nadia Patel", "889 Cedar Lane Suite 201", new(2026, 2, 5), "Book", OrderStatus.Processing),
        new("00014", "Owen Brooks", "167 Birchwood Court", new(2026, 7, 29), "Medicine", OrderStatus.Completed),
        new("00015", "Priya Sharma", "634 Highland Park Rd", new(2026, 8, 15), "Electric", OrderStatus.Rejected),
        new("00016", "Lucas Weber", "290 Sunset Ridge Dr", new(2026, 12, 21), "Mobile", OrderStatus.Completed),
        new("00017", "Hannah Kim", "915 Harbor View Way", new(2026, 4, 30), "Watch", OrderStatus.InTransit),
        new("00018", "Victor Alvarez", "408 Sycamore St Apt. 12", new(2026, 1, 9), "Electric", OrderStatus.Processing),
        new("00019", "Maya Lin", "773 Brookside Circle", new(2026, 9, 4), "Book", OrderStatus.Completed),
        new("00020", "Caleb Foster", "156 Meadow Lane", new(2026, 5, 28), "Medicine", OrderStatus.OnHold),
        new("00021", "Sofia Rossi", "824 Parkview Terrace", new(2026, 11, 23), "Mobile", OrderStatus.Completed),
        new("00022", "Daniel Okafor", "349 Elmhurst Road", new(2026, 2, 5), "Watch", OrderStatus.Rejected),
        new("00023", "Chloe Bennett", "612 Lakeshore Dr", new(2026, 7, 29), "Electric", OrderStatus.InTransit),
        new("00024", "Tariq Hassan", "941 Westgate Ave", new(2026, 8, 15), "Book", OrderStatus.Processing),
        new("00025", "Grace Miller", "238 Willow Creek Ct", new(2026, 12, 21), "Medicine", OrderStatus.Completed),
        new("00026", "Liam Murphy", "567 Pinecrest Blvd", new(2026, 4, 30), "Mobile", OrderStatus.OnHold),
        new("00027", "Amira Farid", "704 Crescent Way", new(2026, 1, 9), "Watch", OrderStatus.Completed),
    ];

    private static readonly DateOnly[] AvailableDates =
    [
        .. Orders
            .Select(order => order.OrderDate)
            .Distinct()
            .OrderByDescending(date => date),
    ];

    private static readonly string[] AvailableOrderTypes =
    [
        .. Orders
            .Select(order => order.OrderType)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(type => type, StringComparer.Ordinal),
    ];

    public IReadOnlyList<DateOnly> GetAvailableDates() => AvailableDates;

    public IReadOnlyList<string> GetAvailableOrderTypes() => AvailableOrderTypes;

    public IReadOnlyList<OrderStatus> GetAvailableStatuses() => Statuses;

    public Task<PagedOrdersResult> GetOrdersAsync(
        OrderFilterCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<OrderItem> query = Orders;

        if (criteria.Date.HasValue)
        {
            query = query.Where(order => order.OrderDate == criteria.Date.Value);
        }

        if (!string.IsNullOrWhiteSpace(criteria.OrderType))
        {
            query = query.Where(order =>
                string.Equals(order.OrderType, criteria.OrderType, StringComparison.Ordinal));
        }

        if (criteria.Status.HasValue)
        {
            query = query.Where(order => order.Status == criteria.Status.Value);
        }

        var filtered = query.ToArray();
        var pageSize = Math.Max(1, criteria.PageSize);
        var totalCount = filtered.Length;
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalCount / pageSize));
        var page = Math.Clamp(criteria.Page, 1, totalPages);

        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArray();

        return Task.FromResult(new PagedOrdersResult(items, totalCount, page, pageSize));
    }
}
