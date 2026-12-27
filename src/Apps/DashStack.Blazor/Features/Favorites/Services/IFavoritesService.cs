using DashStack.Blazor.Features.Favorites.Models;

namespace DashStack.Blazor.Features.Favorites.Services;

public interface IFavoritesService
{
    Task<IReadOnlyList<FavoriteProduct>> GetFavoritesAsync(CancellationToken cancellationToken = default);

    Task<FavoriteProduct> ToggleFavoriteAsync(string productId, CancellationToken cancellationToken = default);

    Task<FavoriteProduct> UpdateProductAsync(
        string productId,
        string name,
        decimal price,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FavoriteProduct>> RestoreDefaultsAsync(CancellationToken cancellationToken = default);
}
