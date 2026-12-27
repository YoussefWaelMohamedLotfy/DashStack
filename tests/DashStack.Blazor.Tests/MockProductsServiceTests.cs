using DashStack.Blazor.Features.Products.Models;
using DashStack.Blazor.Features.Products.Services;

namespace DashStack.Blazor.Tests;

public sealed class MockProductsServiceTests
{
    [Test]
    public async Task GetProductsAsyncReturnsPromoSlidesAndProducts()
    {
        MockProductsService service = new();

        var snapshot = await service.GetProductsAsync();

        await Assert.That(snapshot.PromoSlides.Count).IsEqualTo(3);
        await Assert.That(snapshot.Products.Count).IsEqualTo(6);
        await Assert.That(snapshot.Products[0].Name).IsEqualTo("Apple Watch Series 4");
        await Assert.That(snapshot.Products[0].Price).IsEqualTo(120.00m);
    }

    [Test]
    public async Task ToggleFavoriteAsyncFlipsFavoriteState()
    {
        MockProductsService service = new();

        var toggled = await service.ToggleFavoriteAsync("prod-apple-watch-s4");
        await Assert.That(toggled.IsFavorite).IsTrue();

        var toggledBack = await service.ToggleFavoriteAsync("prod-apple-watch-s4");
        await Assert.That(toggledBack.IsFavorite).IsFalse();
    }

    [Test]
    public async Task UpdateProductAsyncPersistsUpdatedFields()
    {
        MockProductsService service = new();
        ProductEditModel edit = new()
        {
            Id = "prod-apple-watch-s4",
            Name = "Apple Watch Ultra",
            Category = "Wearables",
            Price = 799.50m,
            Rating = 5,
            ReviewCount = 420,
        };

        var updated = await service.UpdateProductAsync(edit);

        await Assert.That(updated.Name).IsEqualTo("Apple Watch Ultra");
        await Assert.That(updated.Price).IsEqualTo(799.50m);
        await Assert.That(updated.Rating).IsEqualTo(5);
        await Assert.That(updated.ReviewCount).IsEqualTo(420);

        var snapshot = await service.GetProductsAsync();
        await Assert.That(snapshot.Products[0].Name).IsEqualTo("Apple Watch Ultra");
    }

    [Test]
    public async Task UpdateProductAsyncThrowsForUnknownProductId()
    {
        MockProductsService service = new();
        ProductEditModel edit = new()
        {
            Id = "missing-id",
            Name = "Ghost Product",
            Category = "Unknown",
            Price = 10.00m,
            Rating = 3,
            ReviewCount = 1,
        };

        await Assert.That(() => service.UpdateProductAsync(edit))
            .Throws<KeyNotFoundException>();
    }

    [Test]
    public async Task GetProductsAsyncHonorsCancelledToken()
    {
        MockProductsService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetProductsAsync(cts.Token))
            .Throws<OperationCanceledException>();
    }
}
