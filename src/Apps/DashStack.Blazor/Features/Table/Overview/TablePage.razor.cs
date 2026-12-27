using DashStack.Blazor.Features.Table.Models;
using DashStack.Blazor.Features.Table.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Table.Overview;

public sealed record ProductUpdateRequest(
    string ProductId,
    string ProductName,
    decimal Price,
    int Pieces);

public partial class TablePage : IDisposable
{
    private CancellationTokenSource? _loadCts;

    [Inject]
    private ITableShowcaseService TableShowcaseService { get; set; } = default!;

    private TableShowcaseSnapshot? Snapshot { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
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
            var snapshot = await TableShowcaseService.GetTableDataAsync(token);
            if (!token.IsCancellationRequested)
            {
                Snapshot = snapshot;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer reload or component disposal.
        }
    }

    private async Task<bool> DeleteProductAsync(string productId)
    {
        var token = _loadCts?.Token ?? CancellationToken.None;
        bool deleted = await TableShowcaseService.DeleteProductAsync(productId, token);
        if (deleted)
        {
            await ReloadAsync();
            StateHasChanged();
        }

        return deleted;
    }

    private async Task<bool> UpdateProductAsync(ProductUpdateRequest request)
    {
        var token = _loadCts?.Token ?? CancellationToken.None;
        bool updated = await TableShowcaseService.UpdateProductAsync(
            request.ProductId,
            request.ProductName,
            request.Price,
            request.Pieces,
            token);

        if (updated)
        {
            await ReloadAsync();
            StateHasChanged();
        }

        return updated;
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
