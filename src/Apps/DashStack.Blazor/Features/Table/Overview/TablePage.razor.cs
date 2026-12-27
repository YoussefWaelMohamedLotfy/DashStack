using DashStack.Blazor.Features.Table.Models;
using DashStack.Blazor.Features.Table.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Table.Overview;

public partial class TablePage : IDisposable
{
    private readonly CancellationTokenSource _lifetimeCts = new();
    private readonly CancellationToken _lifetimeToken;
    private CancellationTokenSource? _loadCts;
    private int _disposed;

    public TablePage()
    {
        _lifetimeToken = _lifetimeCts.Token;
    }

    [Inject]
    private ITableShowcaseService TableShowcaseService { get; set; } = default!;

    private TableShowcaseSnapshot? Snapshot { get; set; }

    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    protected override async Task OnInitializedAsync()
    {
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (IsDisposed || _lifetimeToken.IsCancellationRequested)
        {
            return;
        }

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (IsDisposed || token.IsCancellationRequested)
        {
            if (Interlocked.CompareExchange(ref _loadCts, null, cts) == cts)
            {
                await cts.CancelAsync();
                cts.Dispose();
            }

            return;
        }

        try
        {
            var snapshot = await TableShowcaseService.GetTableDataAsync(token);
            if (!IsDisposed && !token.IsCancellationRequested)
            {
                Snapshot = snapshot;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || _lifetimeToken.IsCancellationRequested)
        {
            // Superseded by a newer reload or component disposal.
        }
    }

    private async Task<bool> DeleteProductAsync(string productId)
    {
        if (IsDisposed || _lifetimeToken.IsCancellationRequested)
        {
            return false;
        }

        try
        {
            bool deleted = await TableShowcaseService.DeleteProductAsync(productId, _lifetimeToken);
            if (deleted && !IsDisposed && !_lifetimeToken.IsCancellationRequested)
            {
                await ReloadAsync();
                if (!IsDisposed && !_lifetimeToken.IsCancellationRequested)
                {
                    StateHasChanged();
                }
            }

            return deleted;
        }
        catch (OperationCanceledException) when (_lifetimeToken.IsCancellationRequested)
        {
            return false;
        }
    }

    private async Task<bool> UpdateProductAsync(ProductUpdateRequest request)
    {
        if (IsDisposed || _lifetimeToken.IsCancellationRequested)
        {
            return false;
        }

        try
        {
            bool updated = await TableShowcaseService.UpdateProductAsync(
                request.ProductId,
                request.ProductName,
                request.Price,
                request.Pieces,
                _lifetimeToken);

            if (updated && !IsDisposed && !_lifetimeToken.IsCancellationRequested)
            {
                await ReloadAsync();
                if (!IsDisposed && !_lifetimeToken.IsCancellationRequested)
                {
                    StateHasChanged();
                }
            }

            return updated;
        }
        catch (OperationCanceledException) when (_lifetimeToken.IsCancellationRequested)
        {
            return false;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        if (loadCts is not null)
        {
            loadCts.Cancel();
            loadCts.Dispose();
        }

        _lifetimeCts.Cancel();
        _lifetimeCts.Dispose();
    }
}
