using Bunit;

using DashStack.Blazor.Features.Favorites;
using DashStack.Blazor.Features.Favorites.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class FavoritesPageTests
{
    [Test]
    public async Task RendersSixFavoritedProductCardsOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Favorites");
        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Apple Watch Series 4");
        await Assert.That(cut.Markup).Contains("Camera Tripod");
    }

    [Test]
    public async Task UnfavoritingAllShowsEmptyStateAndRestoreBringsThemBack()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        for (var i = 0; i < 6; i++)
        {
            await cut.Find(".ds-fav-heart-btn").ClickAsync();
        }

        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(0);
        await Assert.That(cut.Find(".ds-fav-empty-title").TextContent).IsEqualTo("No favorites yet");

        await cut.Find(".ds-fav-empty-btn").ClickAsync();

        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Default favorites restored.");
    }

    [Test]
    public async Task EditingProductUpdatesCardDetails()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Apple Watch Ultra" });
        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "199.99" });
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Apple Watch Ultra");
        await Assert.That(cut.Markup).Contains("$199.99");
    }
}
