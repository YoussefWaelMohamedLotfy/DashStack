using DashStack.Blazor.Features.Products.Models;
using DashStack.Blazor.Features.Products.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Products.Catalog;

public partial class ProductsPage : IDisposable
{
    private readonly Lock _ctsLock = new();
    private readonly HashSet<string> _pendingFavoriteIds = new(StringComparer.Ordinal);
    private CancellationTokenSource? _disposeCts = new();
    private CancellationTokenSource? _loadCts;
    private bool _isSaving;
    private bool _disposed;

    [Inject]
    private IProductsService ProductsService { get; set; } = default!;

    private ProductsSnapshot? Snapshot { get; set; }
    private ProductEditModel? EditingProduct { get; set; }
    private string? EditErrorMessage { get; set; }
    private string? StatusMessage { get; set; }
    private bool IsStatusError { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        var token = await BeginLoadAsync();
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var snapshot = await ProductsService.GetProductsAsync(token);
            if (!token.IsCancellationRequested)
            {
                Snapshot = snapshot;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer load request or component disposal.
        }
    }

    private async Task HandleToggleFavoriteAsync(string productId)
    {
        if (!_pendingFavoriteIds.Add(productId))
        {
            return;
        }

        var token = GetMutationToken();
        if (token.IsCancellationRequested)
        {
            _pendingFavoriteIds.Remove(productId);
            return;
        }

        try
        {
            var updated = await ProductsService.ToggleFavoriteAsync(productId, token);
            if (!token.IsCancellationRequested && Snapshot is not null)
            {
                UpdateFavoriteState(updated.Id, updated.IsFavorite);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Cancelled due to component disposal.
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
        {
            if (!token.IsCancellationRequested)
            {
                IsStatusError = true;
                StatusMessage = ex.Message;
            }
        }
        finally
        {
            _pendingFavoriteIds.Remove(productId);
        }
    }

    private async Task HandleSaveProductAsync(ProductEditModel model)
    {
        if (_isSaving)
        {
            return;
        }

        var token = GetMutationToken();
        if (token.IsCancellationRequested)
        {
            return;
        }

        _isSaving = true;
        EditErrorMessage = null;
        try
        {
            var updated = await ProductsService.UpdateProductAsync(model, token);
            if (!token.IsCancellationRequested && Snapshot is not null)
            {
                ReplaceProduct(updated);
                if (string.Equals(EditingProduct?.Id, updated.Id, StringComparison.Ordinal))
                {
                    EditingProduct = null;
                    EditErrorMessage = null;
                }

                IsStatusError = false;
                StatusMessage = $"Updated \"{updated.Name}\".";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Cancelled due to component disposal.
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
        {
            if (!token.IsCancellationRequested)
            {
                EditErrorMessage = ex.Message;
            }
        }
        finally
        {
            _isSaving = false;
        }
    }

    private void OpenEditModal(ProductItem product)
    {
        if (_isSaving)
        {
            return;
        }

        EditErrorMessage = null;
        EditingProduct = ProductEditModel.FromProduct(product);
    }

    private void CloseEditModal()
    {
        if (_isSaving)
        {
            return;
        }

        EditErrorMessage = null;
        EditingProduct = null;
    }

    private void HandlePromoAction(PromoBannerSlide slide)
    {
        IsStatusError = false;
        StatusMessage = $"Promotion selected: {slide.Heading.ReplaceLineEndings(" ")}.";
    }

    private void DismissStatusMessage()
    {
        IsStatusError = false;
        StatusMessage = null;
    }

    private void UpdateFavoriteState(string productId, bool isFavorite)
    {
        if (Snapshot is null)
        {
            return;
        }

        var updatedList = Snapshot.Products
            .Select(p => string.Equals(p.Id, productId, StringComparison.Ordinal)
                ? p with { IsFavorite = isFavorite }
                : p)
            .ToList();

        Snapshot = Snapshot with { Products = updatedList };
    }

    private void ReplaceProduct(ProductItem updated)
    {
        if (Snapshot is null)
        {
            return;
        }

        var updatedList = Snapshot.Products
            .Select(p => string.Equals(p.Id, updated.Id, StringComparison.Ordinal) ? updated : p)
            .ToList();

        Snapshot = Snapshot with { Products = updatedList };
    }

    private async Task<CancellationToken> BeginLoadAsync()
    {
        CancellationTokenSource? previousCts;
        CancellationToken token;

        lock (_ctsLock)
        {
            if (_disposed || _disposeCts is null)
            {
                return new CancellationToken(canceled: true);
            }

            var cts = CancellationTokenSource.CreateLinkedTokenSource(_disposeCts.Token);
            token = cts.Token;
            previousCts = _loadCts;
            _loadCts = cts;
        }

        if (previousCts is not null)
        {
            try
            {
                await previousCts.CancelAsync();
            }
            finally
            {
                previousCts.Dispose();
            }
        }

        return token;
    }

    private CancellationToken GetMutationToken()
    {
        lock (_ctsLock)
        {
            return _disposed || _disposeCts is null
                ? new CancellationToken(canceled: true)
                : _disposeCts.Token;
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

        CancellationTokenSource? loadCts;
        CancellationTokenSource? disposeCts;

        lock (_ctsLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            loadCts = _loadCts;
            _loadCts = null;
            disposeCts = _disposeCts;
            _disposeCts = null;
        }

        try
        {
            if (loadCts is not null)
            {
                try
                {
                    loadCts.Cancel();
                }
                finally
                {
                    loadCts.Dispose();
                }
            }
        }
        finally
        {
            if (disposeCts is not null)
            {
                try
                {
                    disposeCts.Cancel();
                }
                finally
                {
                    disposeCts.Dispose();
                }
            }
        }
    }
}
