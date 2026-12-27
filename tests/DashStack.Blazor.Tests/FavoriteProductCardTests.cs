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
}
