using DashStack.Blazor.Features.Dashboard.Models;
using DashStack.Blazor.Features.Dashboard.Services;
using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Dashboard.Overview;

public partial class DashboardPage
{
    [Inject]
    private IDashboardService DashboardService { get; set; } = default!;

    private IReadOnlyList<string> AvailableMonths { get; set; } = [];
    private string SelectedMonth { get; set; } = "October";
    private DashboardSnapshot? Snapshot { get; set; }

    protected override async Task OnInitializedAsync()
    {
        AvailableMonths = DashboardService.GetAvailableMonths();
        await LoadMonthAsync(SelectedMonth);
    }

    private async Task LoadMonthAsync(string month)
    {
        SelectedMonth = month;
        Snapshot = await DashboardService.GetDashboardAsync(month);
    }
}
