using DashStack.Blazor.Features.Favorites.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockFavoritesServiceTests
{
    [Test]
    public async Task GetFavoritesAsyncReturnsSixDefaultProductsInOrder()
    {
        MockFavoritesService service = new();

        var products = await service.GetFavoritesAsync();

        await Assert.That(products.Select(p => p.Name).ToArray()).IsEquivalentTo(
            [
                "Apple Watch Series 4",
                "Air-Max-270",
                "Minimal Chair Tool",
                "Amazfit Vip",
                "Gumbo Mouse",
                "Camera Tripod",
            ],
            CollectionOrdering.Matching);
        await Assert.That(products.All(p => p.IsFavorite)).IsTrue();
    }

    [Test]
    public async Task ToggleFavoriteAsyncFlipsFavoriteState()
    {
        MockFavoritesService service = new();

        var removed = await service.ToggleFavoriteAsync("air-max-270");
        await Assert.That(removed.IsFavorite).IsFalse();

        var restored = await service.ToggleFavoriteAsync("air-max-270");
        await Assert.That(restored.IsFavorite).IsTrue();
    }

    [Test]
    public async Task ToggleFavoriteAsyncThrowsForUnknownProduct()
    {
        MockFavoritesService service = new();

        await Assert.That(() => service.ToggleFavoriteAsync("missing-id"))
            .Throws<KeyNotFoundException>();
    }

    [Test]
    public async Task UpdateProductAsyncUpdatesNameAndPrice()
    {
        MockFavoritesService service = new();

        var updated = await service.UpdateProductAsync("gumbo-mouse", "  Gumbo Mouse Pro  ", 49.99m);

        await Assert.That(updated.Name).IsEqualTo("Gumbo Mouse Pro");
        await Assert.That(updated.Price).IsEqualTo(49.99m);
    }

    [Test]
    public async Task UpdateProductAsyncRejectsNegativePrice()
    {
        MockFavoritesService service = new();

        await Assert.That(() => service.UpdateProductAsync("gumbo-mouse", "Gumbo Mouse", -1m))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task RestoreDefaultsAsyncResetsChanges()
    {
        MockFavoritesService service = new();
        await service.ToggleFavoriteAsync("camera-tripod");
        await service.UpdateProductAsync("camera-tripod", "Custom Name", 99.00m);

        var restored = await service.RestoreDefaultsAsync();
        var tripod = restored.Single(p => p.Id == "camera-tripod");

        await Assert.That(tripod.IsFavorite).IsTrue();
        await Assert.That(tripod.Name).IsEqualTo("Camera Tripod");
        await Assert.That(tripod.Price).IsEqualTo(50.00m);
    }

    [Test]
    public async Task GetFavoritesAsyncHonorsCancelledToken()
    {
        MockFavoritesService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetFavoritesAsync(cts.Token))
            .Throws<OperationCanceledException>();
    }
}
