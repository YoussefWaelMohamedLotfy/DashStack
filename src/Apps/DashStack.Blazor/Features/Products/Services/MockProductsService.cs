using DashStack.Blazor.Features.Products.Models;

namespace DashStack.Blazor.Features.Products.Services;

public sealed class MockProductsService : IProductsService
{
    private static readonly IReadOnlyList<PromoBannerSlide> DefaultPromoSlides =
    [
        new(
            DateRange: "September 12-22",
            Heading: "Enjoy free home\ndelivery in this summer",
            Subtitle: "Designer Dresses - Pick from trendy Designer Dress.",
            ActionLabel: "Get Started",
            AccentIconClass: "bi-truck",
            ThemeVariant: "primary"),
        new(
            DateRange: "October 01-15",
            Heading: "Upgrade your daily\nwearables collection",
            Subtitle: "Smart Watches - Save up to 25% on flagship models.",
            ActionLabel: "Get Started",
            AccentIconClass: "bi-smartwatch",
            ThemeVariant: "indigo"),
        new(
            DateRange: "November 05-20",
            Heading: "Studio sound built\nfor everyday focus",
            Subtitle: "Audio Gear - Wireless headsets with spatial clarity.",
            ActionLabel: "Get Started",
            AccentIconClass: "bi-headphones",
            ThemeVariant: "teal"),
    ];

    private readonly List<ProductItem> _products =
    [
        new(
            Id: "prod-apple-watch-s4",
            Name: "Apple Watch Series 4",
            Category: "Wearables",
            Price: 120.00m,
            Rating: 4,
            ReviewCount: 131,
            IsFavorite: false,
            Images:
            [
                new("Front view", "bi-smartwatch", "slate"),
                new("Side profile", "bi-watch", "blue"),
                new("Sport band", "bi-heart-pulse", "rose"),
            ]),
        new(
            Id: "prod-airpods-max",
            Name: "AirPods Max Wireless",
            Category: "Audio",
            Price: 349.00m,
            Rating: 5,
            ReviewCount: 284,
            IsFavorite: true,
            Images:
            [
                new("Midnight finish", "bi-headphones", "blue"),
                new("Audio drivers", "bi-soundwave", "indigo"),
                new("Smart case", "bi-earbuds", "slate"),
            ]),
        new(
            Id: "prod-macbook-pro-14",
            Name: "MacBook Pro 14\"",
            Category: "Laptops",
            Price: 1999.00m,
            Rating: 5,
            ReviewCount: 98,
            IsFavorite: false,
            Images:
            [
                new("Space black", "bi-laptop", "indigo"),
                new("Liquid retina", "bi-display", "slate"),
                new("Pro keyboard", "bi-keyboard", "blue"),
            ]),
        new(
            Id: "prod-ipad-air-m3",
            Name: "iPad Air M3",
            Category: "Tablets",
            Price: 599.00m,
            Rating: 4,
            ReviewCount: 164,
            IsFavorite: false,
            Images:
            [
                new("Front display", "bi-tablet", "teal"),
                new("Pencil bundle", "bi-pen", "blue"),
                new("Landscape stand", "bi-aspect-ratio", "slate"),
            ]),
        new(
            Id: "prod-sony-camera-a7",
            Name: "Alpha Mirror Camera",
            Category: "Photography",
            Price: 1290.00m,
            Rating: 4,
            ReviewCount: 76,
            IsFavorite: true,
            Images:
            [
                new("Lens view", "bi-camera", "amber"),
                new("Shutter dial", "bi-aperture", "slate"),
                new("Travel kit", "bi-camera-reels", "indigo"),
            ]),
        new(
            Id: "prod-homepod-mini",
            Name: "HomePod Studio Mini",
            Category: "Smart Home",
            Price: 99.00m,
            Rating: 4,
            ReviewCount: 215,
            IsFavorite: false,
            Images:
            [
                new("Acoustic mesh", "bi-speaker", "rose"),
                new("Touch surface", "bi-vinyl", "teal"),
                new("Stereo pair", "bi-boombox", "blue"),
            ]),
    ];

    public Task<ProductsSnapshot> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = new ProductsSnapshot(
            PromoSlides: DefaultPromoSlides,
            Products: _products.ToList());

        return Task.FromResult(snapshot);
    }

    public Task<ProductItem> ToggleFavoriteAsync(string productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var index = FindProductIndex(productId);
        var updated = _products[index] with { IsFavorite = !_products[index].IsFavorite };
        _products[index] = updated;

        return Task.FromResult(updated);
    }

    public Task<ProductItem> UpdateProductAsync(ProductEditModel model, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(model.Id);

        if (string.IsNullOrWhiteSpace(model.Name))
        {
            throw new ArgumentException("Product name is required.", nameof(model));
        }

        var trimmedName = model.Name.Trim();
        if (trimmedName.Length is < 2 or > 80)
        {
            throw new ArgumentException("Product name must be between 2 and 80 characters after trimming.", nameof(model));
        }

        if (string.IsNullOrWhiteSpace(model.Category))
        {
            throw new ArgumentException("Category is required.", nameof(model));
        }

        var trimmedCategory = model.Category.Trim();
        if (trimmedCategory.Length > 40)
        {
            throw new ArgumentException("Category must be 40 characters or fewer after trimming.", nameof(model));
        }

        var index = FindProductIndex(model.Id);
        var updated = _products[index] with
        {
            Name = trimmedName,
            Category = trimmedCategory,
            Price = Math.Clamp(model.Price, 0.01m, 999999.99m),
            Rating = Math.Clamp(model.Rating, 1, 5),
            ReviewCount = Math.Clamp(model.ReviewCount, 0, 1_000_000),
        };
        _products[index] = updated;

        return Task.FromResult(updated);
    }

    private int FindProductIndex(string productId)
    {
        var index = _products.FindIndex(p => string.Equals(p.Id, productId, StringComparison.Ordinal));
        if (index < 0)
        {
            throw new KeyNotFoundException($"Product '{productId}' was not found.");
        }

        return index;
    }
}
