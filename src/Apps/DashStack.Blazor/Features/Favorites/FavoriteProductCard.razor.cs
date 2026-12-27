using DashStack.Blazor.Features.Favorites.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Favorites;

public partial class FavoriteProductCard
{
    private const int MaxStars = 5;

    private static readonly ProductSlide FallbackSlide = new("Preview", "bi-box-seam", "ds-slide-blue");

    private int _activeSlideIndex;
    private string? _previousProductId;

    [Parameter, EditorRequired]
    public FavoriteProduct Product { get; set; } = default!;

    [Parameter]
    public EventCallback<string> OnToggleFavorite { get; set; }

    [Parameter]
    public EventCallback<FavoriteProduct> OnEditProduct { get; set; }

    private int ClampedRating => Math.Clamp(Product.Rating, 0, MaxStars);

    private ProductSlide ActiveSlide =>
        Product.Slides.Count == 0
            ? FallbackSlide
            : Product.Slides[_activeSlideIndex % Product.Slides.Count];

    protected override void OnParametersSet()
    {
        if (!string.Equals(_previousProductId, Product.Id, StringComparison.Ordinal))
        {
            _activeSlideIndex = 0;
            _previousProductId = Product.Id;
        }
        else if (Product.Slides.Count > 0 && _activeSlideIndex >= Product.Slides.Count)
        {
            _activeSlideIndex = 0;
        }
    }

    private void ShowPreviousSlide()
    {
        if (Product.Slides.Count <= 1)
        {
            return;
        }

        _activeSlideIndex = (_activeSlideIndex - 1 + Product.Slides.Count) % Product.Slides.Count;
    }

    private void ShowNextSlide()
    {
        if (Product.Slides.Count <= 1)
        {
            return;
        }

        _activeSlideIndex = (_activeSlideIndex + 1) % Product.Slides.Count;
    }

    private Task HandleToggleFavoriteAsync() => OnToggleFavorite.InvokeAsync(Product.Id);

    private Task HandleEditProductAsync() => OnEditProduct.InvokeAsync(Product);
}
