namespace DashStack.Blazor.Features.Favorites.Models;

public sealed record ProductSlide(
    string Label,
    string IconClass,
    string AccentClass);

public sealed record FavoriteProduct(
    string Id,
    string Name,
    decimal Price,
    int Rating,
    int ReviewCount,
    bool IsFavorite,
    IReadOnlyList<ProductSlide> Slides);
