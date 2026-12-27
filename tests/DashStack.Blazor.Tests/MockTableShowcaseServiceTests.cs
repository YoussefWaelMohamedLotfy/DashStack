using DashStack.Blazor.Features.Table.Models;
using DashStack.Blazor.Features.Table.Services;

namespace DashStack.Blazor.Tests;

public sealed class MockTableShowcaseServiceTests
{
    [Test]
    public async Task GetTableDataAsyncReturnsOrdersCoveringAllStatusesAndProducts()
    {
        MockTableShowcaseService service = new();

        var snapshot = await service.GetTableDataAsync();

        await Assert.That(snapshot.Orders.Count).IsEqualTo(7);
        await Assert.That(snapshot.Products.Count).IsEqualTo(6);
        await Assert.That(snapshot.Orders.Select(o => o.Status).Distinct().Count()).IsEqualTo(Enum.GetValues<OrderStatus>().Length);
    }

    [Test]
    public async Task DeleteProductAsyncRemovesExistingProductAndReturnsFalseWhenMissing()
    {
        MockTableShowcaseService service = new();

        bool deleted = await service.DeleteProductAsync("PRD-001");
        bool deletedAgain = await service.DeleteProductAsync("PRD-001");
        var snapshot = await service.GetTableDataAsync();

        await Assert.That(deleted).IsTrue();
        await Assert.That(deletedAgain).IsFalse();
        await Assert.That(snapshot.Products.Any(p => string.Equals(p.Id, "PRD-001", StringComparison.Ordinal))).IsFalse();
    }

    [Test]
    public async Task UpdateProductAsyncUpdatesMatchingProductAndRejectsInvalidInput()
    {
        MockTableShowcaseService service = new();

        bool updated = await service.UpdateProductAsync("PRD-002", "Surface Headphones", 249.50m, 20);
        bool invalid = await service.UpdateProductAsync("PRD-002", " ", -5m, 1);
        var snapshot = await service.GetTableDataAsync();
        var product = snapshot.Products.Single(p => string.Equals(p.Id, "PRD-002", StringComparison.Ordinal));

        await Assert.That(updated).IsTrue();
        await Assert.That(invalid).IsFalse();
        await Assert.That(product.ProductName).IsEqualTo("Surface Headphones");
        await Assert.That(product.Price).IsEqualTo(249.50m);
        await Assert.That(product.Pieces).IsEqualTo(20);
    }

    [Test]
    public async Task GetTableDataAsyncHonorsCancelledToken()
    {
        MockTableShowcaseService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetTableDataAsync(cts.Token))
            .Throws<OperationCanceledException>();
    }
}
