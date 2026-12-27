using DashStack.Blazor.Features.Favorites.Models;

namespace DashStack.Blazor.Features.Favorites.Services;

public sealed class MockFavoritesService : IFavoritesService
{
    private static readonly FavoriteProduct[] DefaultProducts =
    [
        new(
            Id: "apple-watch-series-4",
            Name: "Apple Watch Series 4",
            Price: 120.00m,
            Rating: 4,
            ReviewCount: 131,
            IsFavorite: true,
            Slides:
            [
                new("Space Gray", "bi-smartwatch", "ds-slide-blue"),
                new("Silver Aluminum", "bi-watch", "ds-slide-teal"),
                new("Sport Band", "bi-activity", "ds-slide-indigo"),
            ]),
        new(
            Id: "air-max-270",
            Name: "Air-Max-270",
            Price: 60.00m,
            Rating: 4,
            ReviewCount: 64,
            IsFavorite: true,
            Slides:
            [
                new("Side Profile", "bi-lightning-charge-fill", "ds-slide-coral"),
                new("Air Cushion", "bi-stars", "ds-slide-blue"),
                new("Street Edition", "bi-bag-heart-fill", "ds-slide-amber"),
            ]),
        new(
            Id: "minimal-chair-tool",
            Name: "Minimal Chair Tool",
            Price: 24.59m,
            Rating: 5,
            ReviewCount: 63,
            IsFavorite: true,
            Slides:
            [
                new("Matte White", "bi-box-seam-fill", "ds-slide-teal"),
                new("Natural Oak", "bi-lamp-fill", "ds-slide-amber"),
                new("Studio View", "bi-aspect-ratio-fill", "ds-slide-indigo"),
            ]),
        new(
            Id: "amazfit-vip",
            Name: "Amazfit Vip",
            Price: 78.35m,
            Rating: 5,
            ReviewCount: 154,
            IsFavorite: true,
            Slides:
            [
                new("Midnight Black", "bi-smartwatch", "ds-slide-indigo"),
                new("Fitness View", "bi-heart-pulse-fill", "ds-slide-coral"),
                new("AMOLED Display", "bi-brightness-high-fill", "ds-slide-amber"),
            ]),
        new(
            Id: "gumbo-mouse",
            Name: "Gumbo Mouse",
            Price: 32.42m,
            Rating: 5,
            ReviewCount: 35,
            IsFavorite: true,
            Slides:
            [
                new("Wireless Matte", "bi-mouse2-fill", "ds-slide-blue"),
                new("Ergonomic Grip", "bi-hand-index-thumb-fill", "ds-slide-teal"),
                new("USB-C Dock", "bi-usb-plug-fill", "ds-slide-indigo"),
            ]),
        new(
            Id: "camera-tripod",
            Name: "Camera Tripod",
            Price: 50.00m,
            Rating: 5,
            ReviewCount: 535,
            IsFavorite: true,
            Slides:
            [
                new("Full Height", "bi-camera-fill", "ds-slide-amber"),
                new("Panorama Head", "bi-compass-fill", "ds-slide-coral"),
                new("Travel Fold", "bi-suitcase-lg-fill", "ds-slide-teal"),
            ]),
    ];

    private List<FavoriteProduct> _products = [.. DefaultProducts];

    public Task<IReadOnlyList<FavoriteProduct>> GetFavoritesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<FavoriteProduct> snapshot = [.. _products];
        return Task.FromResult(snapshot);
    }

    public Task<FavoriteProduct> ToggleFavoriteAsync(string productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var index = _products.FindIndex(p => string.Equals(p.Id, productId, StringComparison.Ordinal));
        if (index < 0)
        {
            throw new KeyNotFoundException($"Favorite product '{productId}' was not found.");
        }

        var updated = _products[index] with { IsFavorite = !_products[index].IsFavorite };
        _products[index] = updated;
        return Task.FromResult(updated);
    }

    public Task<FavoriteProduct> UpdateProductAsync(
        string productId,
        string name,
        decimal price,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(price);

        var index = _products.FindIndex(p => string.Equals(p.Id, productId, StringComparison.Ordinal));
        if (index < 0)
        {
            throw new KeyNotFoundException($"Favorite product '{productId}' was not found.");
        }

        var updated = _products[index] with
        {
            Name = name.Trim(),
            Price = price,
        };
        _products[index] = updated;
        return Task.FromResult(updated);
    }

    public Task<IReadOnlyList<FavoriteProduct>> RestoreDefaultsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _products = [.. DefaultProducts];
        IReadOnlyList<FavoriteProduct> snapshot = [.. _products];
        return Task.FromResult(snapshot);
    }
}
