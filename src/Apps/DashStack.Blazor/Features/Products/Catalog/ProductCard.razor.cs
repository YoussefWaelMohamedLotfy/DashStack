using System.Globalization;

using DashStack.Blazor.Features.Products.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Products.Catalog;

public partial class ProductCard
{
    private int _activeImageIndex;

    [Parameter, EditorRequired]
    public ProductItem Product { get; set; } = default!;

    [Parameter]
    public EventCallback<string> OnToggleFavorite { get; set; }

    [Parameter]
    public EventCallback<ProductItem> OnEditRequested { get; set; }

    private int ActiveImageIndex =>
        Product.Images.Count == 0
            ? 0
            : Math.Clamp(_activeImageIndex, 0, Product.Images.Count - 1);

    private ProductImageSlide? CurrentImage =>
        Product.Images.Count == 0
            ? null
            : Product.Images[ActiveImageIndex];

    protected override void OnParametersSet()
    {
        _activeImageIndex = ActiveImageIndex;
    }

    private string CurrentToneCssClass => CurrentImage?.AccentTone switch
    {
        "blue" => "ds-media-blue",
        "indigo" => "ds-media-indigo",
        "teal" => "ds-media-teal",
        "amber" => "ds-media-amber",
        "rose" => "ds-media-rose",
        _ => "ds-media-slate",
    };

    private void ShowPreviousImage()
    {
        if (Product.Images.Count <= 1)
        {
            return;
        }

        _activeImageIndex = (ActiveImageIndex - 1 + Product.Images.Count) % Product.Images.Count;
    }

    private void ShowNextImage()
    {
        if (Product.Images.Count <= 1)
        {
            return;
        }

        _activeImageIndex = (ActiveImageIndex + 1) % Product.Images.Count;
    }

    private Task HandleFavoriteToggleAsync() => OnToggleFavorite.InvokeAsync(Product.Id);

    private Task HandleEditClickAsync() => OnEditRequested.InvokeAsync(Product);

    private static string FormatPrice(decimal price) =>
        price.ToString("$#,0.00", CultureInfo.InvariantCulture);
}
