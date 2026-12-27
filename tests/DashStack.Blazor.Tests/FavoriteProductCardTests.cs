using Bunit;

using DashStack.Blazor.Features.Favorites;
using DashStack.Blazor.Features.Favorites.Models;

namespace DashStack.Blazor.Tests;

public sealed class FavoriteProductCardTests
{
    private static FavoriteProduct CreateSampleProduct(bool isFavorite = true, int rating = 4) =>
        new(
            Id: "sample-watch",
            Name: "Apple Watch Series 4",
            Price: 120.00m,
            Rating: rating,
            ReviewCount: 131,
            IsFavorite: isFavorite,
            Slides:
            [
                new("Space Gray", "bi-smartwatch", "ds-slide-blue"),
                new("Silver Aluminum", "bi-watch", "ds-slide-teal"),
                new("Sport Band", "bi-activity", "ds-slide-indigo"),
            ]);

    [Test]
    public async Task RendersProductDetailsStarsAndActiveHeart()
    {
        await using BunitContext context = new();
        var product = CreateSampleProduct();

        var cut = context.Render<FavoriteProductCard>(parameters => parameters.Add(p => p.Product, product));

        await Assert.That(cut.Find(".ds-fav-title").TextContent).IsEqualTo("Apple Watch Series 4");
        await Assert.That(cut.Find(".ds-fav-title-wrap").ClassList).DoesNotContain("min-w-0");
        await Assert.That(cut.Find(".ds-fav-price").TextContent).IsEqualTo("$120.00");
        await Assert.That(cut.FindAll(".ds-fav-star-filled").Count).IsEqualTo(4);
        await Assert.That(cut.FindAll(".ds-fav-star-empty").Count).IsEqualTo(1);
        await Assert.That(cut.Find(".ds-fav-review-count").TextContent).IsEqualTo("(131)");
        await Assert.That(cut.Find(".ds-fav-heart-btn").ClassList).Contains("is-active");
        await Assert.That(cut.Find(".ds-fav-edit-btn").TextContent.Trim()).IsEqualTo("Edit Product");
    }

    [Test]
    public async Task CarouselArrowsCycleSlidesWithWrapAround()
    {
        await using BunitContext context = new();
        var product = CreateSampleProduct();

        var cut = context.Render<FavoriteProductCard>(parameters => parameters.Add(p => p.Product, product));

        await Assert.That(cut.Find(".ds-fav-slide-label").TextContent).IsEqualTo("Space Gray");

        await cut.Find(".ds-fav-carousel-prev").ClickAsync();
        await Assert.That(cut.Find(".ds-fav-slide-label").TextContent).IsEqualTo("Sport Band");

        await cut.Find(".ds-fav-carousel-next").ClickAsync();
        await Assert.That(cut.Find(".ds-fav-slide-label").TextContent).IsEqualTo("Space Gray");

        await cut.Find(".ds-fav-carousel-next").ClickAsync();
        await Assert.That(cut.Find(".ds-fav-slide-label").TextContent).IsEqualTo("Silver Aluminum");
    }

    [Test]
    public async Task ClickingHeartAndEditButtonsInvokeCallbacks()
    {
        await using BunitContext context = new();
        var product = CreateSampleProduct();
        string? toggledId = null;
        FavoriteProduct? editedProduct = null;

        var cut = context.Render<FavoriteProductCard>(parameters => parameters
            .Add(p => p.Product, product)
            .Add(p => p.OnToggleFavorite, id => toggledId = id)
            .Add(p => p.OnEditProduct, p => editedProduct = p));

        await cut.Find(".ds-fav-heart-btn").ClickAsync();
        await cut.Find(".ds-fav-edit-btn").ClickAsync();

        await Assert.That(toggledId).IsEqualTo("sample-watch");
        await Assert.That(editedProduct).IsEqualTo(product);
    }

    [Test]
    public async Task RatingContainerHasImgRoleAndAccessibleLabel()
    {
        await using BunitContext context = new();
        var product = CreateSampleProduct(rating: 4);

        var cut = context.Render<FavoriteProductCard>(parameters => parameters.Add(p => p.Product, product));

        var rating = cut.Find(".ds-fav-rating");
        await Assert.That(rating.GetAttribute("role")).IsEqualTo("img");
        await Assert.That(rating.GetAttribute("aria-label")).IsEqualTo("Rated 4 out of 5 stars from 131 reviews");
    }

    [Test]
    public async Task EmptySlidesRendersFallbackAndHidesCarouselControls()
    {
        await using BunitContext context = new();
        var product = CreateSampleProduct() with { Slides = [] };

        var cut = context.Render<FavoriteProductCard>(parameters => parameters.Add(p => p.Product, product));

        await Assert.That(cut.Find(".ds-fav-slide-label").TextContent).IsEqualTo("Preview");
        await Assert.That(cut.FindAll(".ds-fav-carousel-btn").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-fav-slide-dots").Count).IsEqualTo(0);
    }

    [Test]
    public async Task SingleSlideHidesCarouselArrowsAndDots()
    {
        await using BunitContext context = new();
        var product = CreateSampleProduct() with
        {
            Slides = [new("Only View", "bi-smartwatch", "ds-slide-blue")],
        };

        var cut = context.Render<FavoriteProductCard>(parameters => parameters.Add(p => p.Product, product));

        await Assert.That(cut.Find(".ds-fav-slide-label").TextContent).IsEqualTo("Only View");
        await Assert.That(cut.FindAll(".ds-fav-carousel-btn").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-fav-slide-dots").Count).IsEqualTo(0);
    }

    [Test]
    [Arguments(-3, 0, 5)]
    [Arguments(8, 5, 0)]
    public async Task OutOfRangeRatingsAreClamped(int rawRating, int expectedFilled, int expectedEmpty)
    {
        await using BunitContext context = new();
        var product = CreateSampleProduct(rating: rawRating);

        var cut = context.Render<FavoriteProductCard>(parameters => parameters.Add(p => p.Product, product));

        await Assert.That(cut.FindAll(".ds-fav-star-filled").Count).IsEqualTo(expectedFilled);
        await Assert.That(cut.FindAll(".ds-fav-star-empty").Count).IsEqualTo(expectedEmpty);
        await Assert.That(cut.Find(".ds-fav-rating").GetAttribute("aria-label"))
            .IsEqualTo($"Rated {expectedFilled} out of 5 stars from 131 reviews");
    }
}
