using DashStack.Blazor.Features.Table.Models;

namespace DashStack.Blazor.Features.Table.Services;

public sealed class MockTableShowcaseService : ITableShowcaseService
{
    private static readonly IReadOnlyList<OrderListRow> SeedOrders =
    [
        new("00001", "Christine Brooks", "089 Kutch Green Apt. 448", "04 Sep 2019", "Electric", OrderStatus.Completed),
        new("00002", "Rosie Pearson", "979 Immanuel Ferry Suite 526", "28 May 2019", "Book", OrderStatus.Processing),
        new("00003", "Darrell Caldwell", "8587 Frida Ports", "23 Nov 2019", "Medicine", OrderStatus.Rejected),
        new("00004", "Gilbert Johnston", "768 Destiny Lake Suite 600", "05 Feb 2019", "Mobile", OrderStatus.Completed),
        new("00005", "Alan Cain", "042 Mylene Throughway", "29 Jul 2019", "Watch", OrderStatus.Processing),
        new("00006", "Alfred Murray", "543 Weinmann Mountain", "15 Aug 2019", "Medicine", OrderStatus.OnHold),
        new("00007", "Maggie Sullivan", "New Scottieberg", "21 Dec 2019", "Watch", OrderStatus.InTransit),
    ];

    private static readonly IReadOnlyList<ProductStockRow> SeedProducts =
    [
        new(
            "PRD-001",
            "Apple Watch Series 4",
            "bi-smartwatch",
            "Digital Product",
            690m,
            63,
            [new("Black", "#1F2429"), new("Silver", "#9EA3A8"), new("Coral", "#F19A8E")]),
        new(
            "PRD-002",
            "Microsoft Headsquare",
            "bi-headphones",
            "Digital Product",
            190m,
            13,
            [new("Black", "#1F2429"), new("Coral", "#F19A8E"), new("Blue", "#4880FF"), new("Gold", "#F5B841")]),
        new(
            "PRD-003",
            "Women's Dress",
            "bi-bag-heart",
            "Fashion",
            640m,
            635,
            [new("Burgundy", "#7F2A3A"), new("Sky Blue", "#88B4F2"), new("Navy", "#1E2A4A"), new("Slate", "#606B7B")]),
        new(
            "PRD-004",
            "Samsung A50",
            "bi-phone",
            "Mobile",
            400m,
            67,
            [new("Navy", "#1E2A4A"), new("Black", "#1F2429"), new("Burgundy", "#7F2A3A")]),
        new(
            "PRD-005",
            "Camera",
            "bi-camera",
            "Electronic",
            420m,
            52,
            [new("Navy", "#1E2A4A"), new("Black", "#1F2429"), new("Burgundy", "#7F2A3A")]),
        new(
            "PRD-006",
            "MacBook Pro 14\"",
            "bi-laptop",
            "Digital Product",
            1999m,
            24,
            [new("Slate", "#606B7B"), new("Silver", "#9EA3A8"), new("Black", "#1F2429")]),
    ];

    private readonly List<ProductStockRow> _products = [.. SeedProducts];

    public Task<TableShowcaseSnapshot> GetTableDataAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        TableShowcaseSnapshot snapshot = new(
            Orders: [.. SeedOrders],
            Products: [.. _products]);

        return Task.FromResult(snapshot);
    }

    public Task<bool> DeleteProductAsync(string productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        int removedCount = _products.RemoveAll(
            product => string.Equals(product.Id, productId, StringComparison.Ordinal));

        return Task.FromResult(removedCount > 0);
    }

    public Task<bool> UpdateProductAsync(
        string productId,
        string productName,
        decimal price,
        int pieces,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        int index = _products.FindIndex(
            product => string.Equals(product.Id, productId, StringComparison.Ordinal));

        if (index < 0 || string.IsNullOrWhiteSpace(productName) || price < 0m || pieces < 0)
        {
            return Task.FromResult(false);
        }

        ProductStockRow current = _products[index];
        _products[index] = current with
        {
            ProductName = productName.Trim(),
            Price = price,
            Pieces = pieces,
        };

        return Task.FromResult(true);
    }
}
