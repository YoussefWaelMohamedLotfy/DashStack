using DashStack.Blazor.Features.UIElements.Models;
using DashStack.Blazor.Features.UIElements.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.UIElements.Charts;

public partial class UiElementsPage : IDisposable
{
    private CancellationTokenSource? _loadCts;

    [Inject]
    private IUiElementsService UiElementsService { get; set; } = default!;

    private IReadOnlyList<string> AvailableFilters { get; set; } = [];
    private string SelectedFilter { get; set; } = MockUiElementsService.DefaultFilter;
    private UiElementsSnapshot? Snapshot { get; set; }

    private bool IsDefaultFilter =>
        string.Equals(SelectedFilter, MockUiElementsService.DefaultFilter, StringComparison.Ordinal);

    protected override async Task OnInitializedAsync()
    {
        AvailableFilters = UiElementsService.GetAvailableFilters();
        await LoadFilterAsync(SelectedFilter);
    }

    private async Task HandleFilterChangedAsync(ChangeEventArgs e)
    {
        var value = e.Value?.ToString();
        if (!string.IsNullOrWhiteSpace(value))
        {
            await LoadFilterAsync(value);
        }
    }

    private Task ResetFilterAsync() => LoadFilterAsync(MockUiElementsService.DefaultFilter);

    private async Task LoadFilterAsync(string filter)
    {
        SelectedFilter = filter;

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
            var snapshot = await UiElementsService.GetSnapshotAsync(filter, token);
            if (!token.IsCancellationRequested &&
                string.Equals(SelectedFilter, filter, StringComparison.Ordinal))
            {
                Snapshot = snapshot;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer filter selection or component disposal.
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
