using DashStack.Blazor.Features.Products.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Products.Catalog;

public partial class FeaturedPromoCarousel
{
    private int _activeIndex;

    [Parameter, EditorRequired]
    public IReadOnlyList<PromoBannerSlide> Slides { get; set; } = [];

    [Parameter]
    public EventCallback<PromoBannerSlide> OnActionClicked { get; set; }

    private int ActiveIndex => Slides.Count == 0 ? 0 : Math.Clamp(_activeIndex, 0, Slides.Count - 1);

    private PromoBannerSlide? CurrentSlide =>
        Slides.Count == 0 ? null : Slides[ActiveIndex];

    protected override void OnParametersSet()
    {
        _activeIndex = ActiveIndex;
    }

    private string ThemeVariantCssClass => CurrentSlide?.ThemeVariant switch
    {
        "indigo" => "ds-promo-indigo",
        "teal" => "ds-promo-teal",
        _ => "ds-promo-primary",
    };

    private void ShowPreviousSlide()
    {
        if (Slides.Count <= 1)
        {
            return;
        }

        _activeIndex = (ActiveIndex - 1 + Slides.Count) % Slides.Count;
    }

    private void ShowNextSlide()
    {
        if (Slides.Count <= 1)
        {
            return;
        }

        _activeIndex = (ActiveIndex + 1) % Slides.Count;
    }

    private void GoToSlide(int index)
    {
        if (index >= 0 && index < Slides.Count)
        {
            _activeIndex = index;
        }
    }

    private async Task HandleActionClickAsync()
    {
        if (CurrentSlide is not null)
        {
            await OnActionClicked.InvokeAsync(CurrentSlide);
        }
    }
}
