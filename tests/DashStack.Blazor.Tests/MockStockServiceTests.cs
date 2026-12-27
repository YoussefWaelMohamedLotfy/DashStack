using DashStack.Blazor.Features.ProductStock.Models;
using DashStack.Blazor.Features.ProductStock.Services;

namespace DashStack.Blazor.Tests;

public sealed class MockStockServiceTests
{
    [Test]
    public async Task GetStockAsyncReturnsFirstPageOfSeededInventory()
    {
        MockStockService service = new();

        var result = await service.GetStockAsync(searchQuery: null, page: 1, pageSize: 9);

        await Assert.That(result.TotalCount).IsEqualTo(78);
        await Assert.That(result.Page).IsEqualTo(1);
        await Assert.That(result.PageSize).IsEqualTo(9);
        await Assert.That(result.Items.Count).IsEqualTo(9);
    }

    [Test]
    public async Task GetStockAsyncFiltersByProductNameCaseInsensitively()
    {
        MockStockService service = new();

        var result = await service.GetStockAsync(searchQuery: "apple watch", page: 1, pageSize: 20);

        await Assert.That(result.TotalCount).IsGreaterThan(0);
        await Assert.That(result.Items.All(item =>
            item.ProductName.Contains("Apple Watch", StringComparison.OrdinalIgnoreCase))).IsTrue();
    }

    [Test]
    public async Task UpdateStockAsyncUpdatesExistingItemAndReturnsUpdatedCopy()
    {
        MockStockService service = new();
        StockItemUpdate update = new(Id: 1, ProductName: "Apple Watch Ultra", Category: "Wearables", Price: 799.50m, Piece: 12);

        var updated = await service.UpdateStockAsync(update);

        await Assert.That(updated).IsNotNull();
        await Assert.That(updated!.ProductName).IsEqualTo("Apple Watch Ultra");
        await Assert.That(updated.Category).IsEqualTo("Wearables");
        await Assert.That(updated.Price).IsEqualTo(799.50m);
        await Assert.That(updated.Piece).IsEqualTo(12);
    }

    [Test]
    public async Task UpdateStockAsyncReturnsNullForUnknownId()
    {
        MockStockService service = new();
        StockItemUpdate update = new(Id: 9999, ProductName: "Missing", Category: "None", Price: 10m, Piece: 1);

        var updated = await service.UpdateStockAsync(update);

        await Assert.That(updated).IsNull();
    }

    [Test]
    public async Task DeleteStockAsyncRemovesItemAndDecrementsTotalCount()
    {
        MockStockService service = new();

        var deleted = await service.DeleteStockAsync(1);
        var result = await service.GetStockAsync(searchQuery: null, page: 1, pageSize: 9);

        await Assert.That(deleted).IsTrue();
        await Assert.That(result.TotalCount).IsEqualTo(77);
    }

    [Test]
    public async Task GetStockAsyncHonorsCancelledToken()
    {
        MockStockService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetStockAsync(null, 1, 9, cts.Token))
            .Throws<OperationCanceledException>();
    }
}
