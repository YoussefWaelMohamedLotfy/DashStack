using Bunit;

using DashStack.Blazor.Features.Products.Catalog;
using DashStack.Blazor.Features.Products.Models;

namespace DashStack.Blazor.Tests;

public sealed class FeaturedPromoCarouselTests
{
    [Test]
    public async Task CyclesSlidesWithArrowsAndDots()
    {
        await using BunitContext context = new();
        IReadOnlyList<PromoBannerSlide> slides =
        [
            new("Sep 12-22", "First Promo", "Subtitle one", "Get Started", "bi-truck", "primary"),
            new("Oct 01-15", "Second Promo", "Subtitle two", "Get Started", "bi-smartwatch", "indigo"),
            new("Nov 05-20", "Third Promo", "Subtitle three", "Get Started", "bi-headphones", "teal"),
        ];

        var cut = context.Render<FeaturedPromoCarousel>(parameters => parameters.Add(p => p.Slides, slides));

        await Assert.That(cut.Find(".ds-promo-dots").GetAttribute("role")).IsEqualTo("group");
        await Assert.That(cut.Find(".ds-promo-heading").TextContent).IsEqualTo("First Promo");

        await cut.Find(".ds-promo-arrow-next").ClickAsync(new());
        await Assert.That(cut.Find(".ds-promo-heading").TextContent).IsEqualTo("Second Promo");

        await cut.Find(".ds-promo-arrow-prev").ClickAsync(new());
        await Assert.That(cut.Find(".ds-promo-heading").TextContent).IsEqualTo("First Promo");

        await cut.Find("button[aria-label='Go to slide 3']").ClickAsync(new());
        await Assert.That(cut.Find(".ds-promo-heading").TextContent).IsEqualTo("Third Promo");
    }

    [Test]
    public async Task ClampsActiveIndexWhenSlidesShrinkDynamically()
    {
        await using BunitContext context = new();
        IReadOnlyList<PromoBannerSlide> initialSlides =
        [
            new("Sep 12-22", "First Promo", "Subtitle one", "Get Started", "bi-truck", "primary"),
            new("Oct 01-15", "Second Promo", "Subtitle two", "Get Started", "bi-smartwatch", "indigo"),
            new("Nov 05-20", "Third Promo", "Subtitle three", "Get Started", "bi-headphones", "teal"),
        ];

        var cut = context.Render<FeaturedPromoCarousel>(parameters => parameters.Add(p => p.Slides, initialSlides));
        await cut.Find("button[aria-label='Go to slide 3']").ClickAsync(new());
        await Assert.That(cut.Find(".ds-promo-heading").TextContent).IsEqualTo("Third Promo");

        IReadOnlyList<PromoBannerSlide> fewerSlides = initialSlides.Take(2).ToList();
        cut.Render(parameters => parameters.Add(p => p.Slides, fewerSlides));

        await Assert.That(cut.Find(".ds-promo-heading").TextContent).IsEqualTo("Second Promo");
        await Assert.That(cut.Find("button[aria-label='Go to slide 2']").GetAttribute("aria-current")).IsEqualTo("true");

        await cut.Find(".ds-promo-arrow-next").ClickAsync(new());
        await Assert.That(cut.Find(".ds-promo-heading").TextContent).IsEqualTo("First Promo");
    }
}
