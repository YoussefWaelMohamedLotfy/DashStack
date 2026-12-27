using Bunit;

using DashStack.Blazor.Features.Products.Catalog;
using DashStack.Blazor.Features.Products.Models;

namespace DashStack.Blazor.Tests;

public sealed class ProductCardTests
{
    [Test]
    public async Task RendersDetailsStarsAndCyclesImages()
    {
        await using BunitContext context = new();
        ProductItem product = new(
            Id: "p-1",
            Name: "Test Watch",
            Category: "Wearables",
            Price: 120.00m,
            Rating: 4,
            ReviewCount: 131,
            IsFavorite: false,
            Images:
            [
                new("Front view", "bi-smartwatch", "slate"),
                new("Side profile", "bi-watch", "blue"),
            ]);

        var cut = context.Render<ProductCard>(parameters => parameters.Add(p => p.Product, product));

        await Assert.That(cut.Find(".ds-product-title").TextContent).IsEqualTo("Test Watch");
        await Assert.That(cut.Find(".ds-product-price").TextContent).IsEqualTo("$120.00");
        await Assert.That(cut.FindAll(".ds-star-filled").Count).IsEqualTo(4);
        await Assert.That(cut.FindAll(".ds-star-empty").Count).IsEqualTo(1);
        await Assert.That(cut.Find(".ds-review-count").TextContent).IsEqualTo("(131)");
        await Assert.That(cut.Find(".ds-product-rating").GetAttribute("role")).IsEqualTo("img");
        await Assert.That(cut.Find(".ds-review-count").GetAttribute("aria-hidden")).IsEqualTo("true");
        await Assert.That(cut.Find(".ds-product-view-badge").TextContent).IsEqualTo("Front view");
        await Assert.That(cut.Find(".ds-edit-product-btn").GetAttribute("aria-label")).IsEqualTo("Edit Product: Test Watch");

        await cut.Find(".ds-product-arrow-next").ClickAsync(new());
        await Assert.That(cut.Find(".ds-product-view-badge").TextContent).IsEqualTo("Side profile");

        await cut.Find(".ds-product-arrow-prev").ClickAsync(new());
        await Assert.That(cut.Find(".ds-product-view-badge").TextContent).IsEqualTo("Front view");
    }

    [Test]
    public async Task ClampsActiveImageIndexWhenImagesShrink()
    {
        await using BunitContext context = new();
        ProductItem product = new(
            Id: "p-1",
            Name: "Test Watch",
            Category: "Wearables",
            Price: 120.00m,
            Rating: 4,
            ReviewCount: 131,
            IsFavorite: false,
            Images:
            [
                new("Front view", "bi-smartwatch", "slate"),
                new("Side profile", "bi-watch", "blue"),
                new("Rear view", "bi-battery-charging", "teal"),
            ]);

        var cut = context.Render<ProductCard>(parameters => parameters.Add(p => p.Product, product));
        await cut.Find(".ds-product-arrow-prev").ClickAsync(new());
        await Assert.That(cut.Find(".ds-product-view-badge").TextContent).IsEqualTo("Rear view");

        var shrunk = product with
        {
            Images =
            [
                new("Front view", "bi-smartwatch", "slate"),
                new("Side profile", "bi-watch", "blue"),
            ],
        };

        cut.Render(parameters => parameters.Add(p => p.Product, shrunk));
        await Assert.That(cut.Find(".ds-product-view-badge").TextContent).IsEqualTo("Side profile");

        await cut.Find(".ds-product-arrow-next").ClickAsync(new());
        await Assert.That(cut.Find(".ds-product-view-badge").TextContent).IsEqualTo("Front view");
    }
}
