using DashStack.Blazor.Features.Favorites.Models;
using DashStack.Blazor.Features.Favorites.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Favorites;

public partial class FavoritesPage : IDisposable
{
    private CancellationTokenSource? _loadCts;

    [Inject]
    private IFavoritesService FavoritesService { get; set; } = default!;

    private IReadOnlyList<FavoriteProduct> AllProducts { get; set; } = [];
    private IReadOnlyList<FavoriteProduct> VisibleFavorites { get; set; } = [];
    private bool IsLoaded { get; set; }
    private string? StatusMessage { get; set; }

    private FavoriteProduct? EditingProduct { get; set; }
    private string EditName { get; set; } = string.Empty;
    private decimal EditPrice { get; set; }
    private string? EditError { get; set; }

    private int RemovedCount => AllProducts.Count - VisibleFavorites.Count;

    protected override async Task OnInitializedAsync()
    {
        await LoadFavoritesAsync();
    }

    private async Task LoadFavoritesAsync()
    {
        var token = await BeginOperationAsync();
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var products = await FavoritesService.GetFavoritesAsync(token);
            if (!token.IsCancellationRequested)
            {
                SetProducts(products);
                IsLoaded = true;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
    }

    private async Task ToggleFavoriteAsync(string productId)
    {
        var token = await BeginOperationAsync();
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var updated = await FavoritesService.ToggleFavoriteAsync(productId, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            SetProducts(ReplaceProduct(AllProducts, updated));
            StatusMessage = updated.IsFavorite
                ? $"Restored {updated.Name} to favorites."
                : $"Removed {updated.Name} from favorites.";

            if (EditingProduct is not null && string.Equals(EditingProduct.Id, productId, StringComparison.Ordinal))
            {
                CloseEditDialog();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
    }

    private async Task RestoreDefaultsAsync()
    {
        var token = await BeginOperationAsync();
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var restored = await FavoritesService.RestoreDefaultsAsync(token);
            if (!token.IsCancellationRequested)
            {
                SetProducts(restored);
                StatusMessage = "Default favorites restored.";
                CloseEditDialog();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
    }

    private void OpenEditDialog(FavoriteProduct product)
    {
        EditingProduct = product;
        EditName = product.Name;
        EditPrice = product.Price;
        EditError = null;
    }

    private void CloseEditDialog()
    {
        EditingProduct = null;
        EditName = string.Empty;
        EditPrice = 0m;
        EditError = null;
    }

    private async Task SaveEditAsync()
    {
        if (EditingProduct is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(EditName))
        {
            EditError = "Product name is required.";
            return;
        }

        if (EditPrice < 0m)
        {
            EditError = "Price must be zero or greater.";
            return;
        }

        var token = await BeginOperationAsync();
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var updated = await FavoritesService.UpdateProductAsync(
                EditingProduct.Id,
                EditName,
                EditPrice,
                token);

            if (!token.IsCancellationRequested)
            {
                SetProducts(ReplaceProduct(AllProducts, updated));
                StatusMessage = $"Updated {updated.Name}.";
                CloseEditDialog();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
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

    private void SetProducts(IReadOnlyList<FavoriteProduct> products)
    {
        AllProducts = products;
        VisibleFavorites = [.. products.Where(product => product.IsFavorite)];
    }

    private static FavoriteProduct[] ReplaceProduct(
        IReadOnlyList<FavoriteProduct> products,
        FavoriteProduct updated)
    {
        var next = new FavoriteProduct[products.Count];
        for (var i = 0; i < products.Count; i++)
        {
            next[i] = string.Equals(products[i].Id, updated.Id, StringComparison.Ordinal)
                ? updated
                : products[i];
        }

        return next;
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
