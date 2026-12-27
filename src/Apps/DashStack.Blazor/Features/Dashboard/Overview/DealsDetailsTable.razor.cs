using System.Globalization;

using DashStack.Blazor.Features.Dashboard.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Dashboard.Overview;

public partial class DealsDetailsTable
{
    [Parameter, EditorRequired]
    public IReadOnlyList<DealRow> Deals { get; set; } = [];

    [Parameter, EditorRequired]
    public string SelectedMonth { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public IReadOnlyList<string> Months { get; set; } = [];

    [Parameter]
    public EventCallback<string> OnMonthChanged { get; set; }

    private async Task HandleMonthChangedAsync(ChangeEventArgs e)
    {
        var value = e.Value?.ToString();
        if (!string.IsNullOrWhiteSpace(value))
        {
            await OnMonthChanged.InvokeAsync(value);
        }
    }

    private static string FormatCurrency(decimal amount) =>
        amount.ToString("$#,0", CultureInfo.InvariantCulture);

    private static string GetStatusCssClass(DealStatus status) => status switch
    {
        DealStatus.Delivered => "ds-status-delivered",
        DealStatus.Pending => "ds-status-pending",
        DealStatus.Rejected => "ds-status-rejected",
        _ => "ds-status-pending",
    };
}
