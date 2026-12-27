using DashStack.Blazor.Features.Products.Models;
using DashStack.Blazor.Features.Products.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Products.Catalog;

public partial class ProductsPage : IDisposable
{
    private CancellationTokenSource? _loadCts;

    [Inject]
    private IProductsService ProductsService { get; set; } = default!;

    private ProductsSnapshot? Snapshot { get; set; }
    private ProductEditModel? EditingProduct { get; set; }
    private string? StatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadProductsAsync();
    }

    private async Task LoadProductsAsync()
    {
        var token = await BeginOperationAsync();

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
            // Superseded by a newer request or component disposal.
        }
    }

    private async Task HandleToggleFavoriteAsync(string productId)
    {
        var token = await BeginOperationAsync();

        try
        {
            var updated = await ProductsService.ToggleFavoriteAsync(productId, token);
            if (!token.IsCancellationRequested && Snapshot is not null)
            {
                ReplaceProduct(updated);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
    }

    private async Task HandleSaveProductAsync(ProductEditModel model)
    {
        var token = await BeginOperationAsync();

        try
        {
            var updated = await ProductsService.UpdateProductAsync(model, token);
            if (!token.IsCancellationRequested && Snapshot is not null)
            {
                ReplaceProduct(updated);
                EditingProduct = null;
                StatusMessage = $"Updated \"{updated.Name}\".";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
    }

    private void OpenEditModal(ProductItem product)
    {
        EditingProduct = ProductEditModel.FromProduct(product);
    }

    private void CloseEditModal()
    {
        EditingProduct = null;
    }

    private void HandlePromoAction(PromoBannerSlide slide)
    {
        StatusMessage = $"Promotion selected: {slide.Heading.Replace("\n", " ", StringComparison.Ordinal)}.";
    }

    private void DismissStatusMessage()
    {
        StatusMessage = null;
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

    private async Task<CancellationToken> BeginOperationAsync()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        return token;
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
