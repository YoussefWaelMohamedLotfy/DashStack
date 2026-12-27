using DashStack.Blazor.Features.Table.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Table.Overview;

public partial class OrderListSection
{
    private const string AllStatuses = "All";

    [Parameter, EditorRequired]
    public IReadOnlyList<OrderListRow> Orders { get; set; } = [];

    private string SearchQuery { get; set; } = string.Empty;
    private string SelectedStatusFilter { get; set; } = AllStatuses;

    private IReadOnlyList<OrderListRow> GetFilteredOrders() => [.. Orders.Where(MatchesFilter)];

    private bool MatchesFilter(OrderListRow order)
    {
        if (!string.Equals(SelectedStatusFilter, AllStatuses, StringComparison.Ordinal)
            && (!Enum.TryParse<OrderStatus>(SelectedStatusFilter, out var selectedStatus)
                || !Enum.IsDefined(selectedStatus)
                || order.Status != selectedStatus))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            return true;
        }

        string query = SearchQuery.Trim();
        return order.Id.Contains(query, StringComparison.OrdinalIgnoreCase)
            || order.CustomerName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || order.Address.Contains(query, StringComparison.OrdinalIgnoreCase)
            || order.DateText.Contains(query, StringComparison.OrdinalIgnoreCase)
            || order.Type.Contains(query, StringComparison.OrdinalIgnoreCase)
            || GetStatusLabel(order.Status).Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void HandleSearchInput(ChangeEventArgs e)
    {
        SearchQuery = e.Value?.ToString() ?? string.Empty;
    }

    private void HandleStatusFilterChanged(ChangeEventArgs e)
    {
        SelectedStatusFilter = e.Value?.ToString() ?? AllStatuses;
    }

    private static string GetStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Completed => "Completed",
        OrderStatus.Processing => "Processing",
        OrderStatus.Rejected => "Rejected",
        OrderStatus.OnHold => "On Hold",
        OrderStatus.InTransit => "In Transit",
        _ => "Unknown",
    };

    private static string GetStatusCssClass(OrderStatus status) => status switch
    {
        OrderStatus.Completed => "ds-order-completed",
        OrderStatus.Processing => "ds-order-processing",
        OrderStatus.Rejected => "ds-order-rejected",
        OrderStatus.OnHold => "ds-order-onhold",
        OrderStatus.InTransit => "ds-order-intransit",
        _ => "ds-order-processing",
    };
}
