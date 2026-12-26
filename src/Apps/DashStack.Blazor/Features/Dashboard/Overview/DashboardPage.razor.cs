using DashStack.Blazor.Features.Dashboard.Models;
using DashStack.Blazor.Features.Dashboard.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Dashboard.Overview;

public partial class DashboardPage : IDisposable
{
    private CancellationTokenSource? _loadCts;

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
            var snapshot = await DashboardService.GetDashboardAsync(month, token);
            if (!token.IsCancellationRequested &&
                string.Equals(SelectedMonth, month, StringComparison.Ordinal))
            {
                Snapshot = snapshot;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer month selection or component disposal.
        }
    }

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
