using Bunit;

using DashStack.Blazor.Features.Products.Catalog;
using DashStack.Blazor.Features.Products.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class ProductsPageTests
{
    [Test]
    public async Task RendersPromoBannerAndProductGridOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();

        var cut = context.Render<ProductsPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Products");
        await Assert.That(cut.Find(".ds-promo-banner")).IsNotNull();
        await Assert.That(cut.Markup).Contains("September 12-22");
        await Assert.That(cut.FindAll(".ds-product-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Apple Watch Series 4");
        await Assert.That(cut.Markup).Contains("$120.00");
        await Assert.That(cut.Markup).Contains("(131)");
    }

    [Test]
    public async Task ClickingFavoriteButtonTogglesFavoriteState()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();

        var cut = context.Render<ProductsPage>();
        var favoriteButton = cut.Find("button[aria-label='Add Apple Watch Series 4 to favorites']");

        await favoriteButton.ClickAsync(new());

        var updatedButton = cut.Find("button[aria-label='Remove Apple Watch Series 4 from favorites']");
        await Assert.That(updatedButton.GetAttribute("aria-pressed")).IsEqualTo("true");
    }

    [Test]
    public async Task EditingProductOpensModalAndSavesChanges()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();

        var cut = context.Render<ProductsPage>();
        await cut.Find(".ds-edit-product-btn").ClickAsync(new());

        await Assert.That(cut.Find("[role='dialog']")).IsNotNull();

        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Apple Watch SE" });
        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "249.99" });
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Apple Watch SE");
        await Assert.That(cut.Markup).Contains("$249.99");
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Apple Watch SE");
    }

    [Test]
    public async Task ClickingGetStartedShowsStatusNotification()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();

        var cut = context.Render<ProductsPage>();
        await cut.Find(".ds-promo-cta").ClickAsync(new());

        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Promotion selected");
    }
}
