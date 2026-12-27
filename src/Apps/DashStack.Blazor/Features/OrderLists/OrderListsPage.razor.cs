using System.Globalization;

using DashStack.Blazor.Features.OrderLists.Models;
using DashStack.Blazor.Features.OrderLists.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.OrderLists;

public partial class OrderListsPage : IDisposable
{
    private const int DefaultPageSize = 9;
    private const string DateValueFormat = "yyyy-MM-dd";
    private const string DateDisplayFormat = "dd MMM yyyy";

    private CancellationTokenSource? _loadCts;
    private int _requestVersion;

    [Inject]
    private IOrdersService OrdersService { get; set; } = default!;

    private IReadOnlyList<DateOnly> AvailableDates { get; set; } = [];
    private IReadOnlyList<string> AvailableOrderTypes { get; set; } = [];
    private IReadOnlyList<OrderStatus> AvailableStatuses { get; set; } = [];

    private DateOnly? SelectedDate { get; set; }
    private string SelectedOrderType { get; set; } = string.Empty;
    private OrderStatus? SelectedStatus { get; set; }
    private int CurrentPage { get; set; } = 1;

    private PagedOrdersResult? Result { get; set; }

    private string SelectedDateValue => SelectedDate.HasValue ? FormatDateValue(SelectedDate.Value) : string.Empty;

    private string SelectedStatusValue => SelectedStatus.HasValue ? SelectedStatus.Value.ToString() : string.Empty;

    protected override async Task OnInitializedAsync()
    {
        AvailableDates = OrdersService.GetAvailableDates();
        AvailableOrderTypes = OrdersService.GetAvailableOrderTypes();
        AvailableStatuses = OrdersService.GetAvailableStatuses();
        await LoadOrdersAsync();
    }

    private async Task HandleDateChangedAsync(ChangeEventArgs e)
    {
        var raw = e.Value?.ToString();
        SelectedDate = DateOnly.TryParseExact(
            raw,
            DateValueFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsed)
            ? parsed
            : null;
        CurrentPage = 1;
        await LoadOrdersAsync();
    }

    private async Task HandleOrderTypeChangedAsync(ChangeEventArgs e)
    {
        SelectedOrderType = e.Value?.ToString() ?? string.Empty;
        CurrentPage = 1;
        await LoadOrdersAsync();
    }

    private async Task HandleStatusChangedAsync(ChangeEventArgs e)
    {
        var raw = e.Value?.ToString();
        SelectedStatus = Enum.TryParse<OrderStatus>(raw, ignoreCase: false, out var parsed)
            && Enum.IsDefined(parsed)
            ? parsed
            : null;
        CurrentPage = 1;
        await LoadOrdersAsync();
    }

    private async Task ResetFiltersAsync()
    {
        SelectedDate = null;
        SelectedOrderType = string.Empty;
        SelectedStatus = null;
        CurrentPage = 1;
        await LoadOrdersAsync();
    }

    private async Task PreviousPageAsync()
    {
        if (Result is null || !Result.HasPreviousPage)
        {
            return;
        }

        CurrentPage = Result.Page - 1;
        await LoadOrdersAsync();
    }

    private async Task NextPageAsync()
    {
        if (Result is null || !Result.HasNextPage)
        {
            return;
        }

        CurrentPage = Result.Page + 1;
        await LoadOrdersAsync();
    }

    private async Task LoadOrdersAsync()
    {
        var requestVersion = Interlocked.Increment(ref _requestVersion);
        var criteria = new OrderFilterCriteria(
            Date: SelectedDate,
            OrderType: string.IsNullOrWhiteSpace(SelectedOrderType) ? null : SelectedOrderType,
            Status: SelectedStatus,
            Page: CurrentPage,
            PageSize: DefaultPageSize);

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var result = await OrdersService.GetOrdersAsync(criteria, token);
            if (!token.IsCancellationRequested && requestVersion == Volatile.Read(ref _requestVersion))
            {
                Result = result;
                CurrentPage = result.Page;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer filter/page change or component disposal.
        }
    }

    private static string FormatDateValue(DateOnly date) =>
        date.ToString(DateValueFormat, CultureInfo.InvariantCulture);

    private static string FormatDateDisplay(DateOnly date) =>
        date.ToString(DateDisplayFormat, CultureInfo.InvariantCulture);

    private static string GetStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Completed => "Completed",
        OrderStatus.Processing => "Processing",
        OrderStatus.Rejected => "Rejected",
        OrderStatus.OnHold => "On Hold",
        OrderStatus.InTransit => "In Transit",
        _ => status.ToString(),
    };

    private static string GetStatusCssClass(OrderStatus status) => status switch
    {
        OrderStatus.Completed => "ds-order-status-completed",
        OrderStatus.Processing => "ds-order-status-processing",
        OrderStatus.Rejected => "ds-order-status-rejected",
        OrderStatus.OnHold => "ds-order-status-on-hold",
        OrderStatus.InTransit => "ds-order-status-in-transit",
        _ => "ds-order-status-processing",
    };

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        var cts = Interlocked.Exchange(ref _loadCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
