using DashStack.Blazor.Features.ProductStock.Models;

namespace DashStack.Blazor.Features.ProductStock.Services;

public sealed class MockStockService : IStockService
{
    private const int SeedCount = 78;

    private static readonly StockColorOption Black = new("Black", "#1F242D");
    private static readonly StockColorOption Slate = new("Slate", "#8E939D");
    private static readonly StockColorOption Coral = new("Coral", "#F17F7F");
    private static readonly StockColorOption Rose = new("Rose", "#E95479");
    private static readonly StockColorOption Navy = new("Navy", "#2E3A59");
    private static readonly StockColorOption Sky = new("Sky", "#5F8CFF");
    private static readonly StockColorOption Mint = new("Mint", "#00B69B");
    private static readonly StockColorOption Amber = new("Amber", "#FCBE2D");
    private static readonly StockColorOption Violet = new("Violet", "#8280FF");
    private static readonly StockColorOption Burgundy = new("Burgundy", "#7D2E46");

    private static readonly StockTemplate[] Templates =
    [
        new("Apple Watch Series 4", "Digital Product", 690.00m, 63, "bi-smartwatch", [Black, Slate, Coral]),
        new("Microsoft Headsquare", "Digital Product", 190.00m, 13, "bi-headphones", [Black, Rose, Sky, Amber]),
        new("Women's Dress", "Fashion", 640.00m, 635, "bi-bag-heart", [Burgundy, Sky, Navy, Violet]),
        new("Samsung A50", "Mobile", 400.00m, 67, "bi-phone", [Navy, Black, Burgundy]),
        new("Camera", "Electronic", 420.00m, 52, "bi-camera", [Navy, Black, Burgundy]),
        new("MacBook Pro 14\"", "Digital Product", 1999.00m, 24, "bi-laptop", [Slate, Black]),
        new("AirPods Max", "Electronic", 549.00m, 41, "bi-earbuds", [Black, Mint, Sky, Coral]),
        new("iPad Air M3", "Digital Product", 599.00m, 38, "bi-tablet", [Slate, Sky, Violet]),
        new("Mechanical Keyboard", "Accessory", 145.00m, 89, "bi-keyboard", [Black, Mint, Amber]),
    ];

    private readonly List<StockItem> _items = CreateSeedItems();

    public Task<StockPageResult> GetStockAsync(
        string? searchQuery,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedPageSize = Math.Max(1, pageSize);
        IEnumerable<StockItem> filtered = _items;

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var term = searchQuery.Trim();
            filtered = filtered.Where(item =>
                item.ProductName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.Category.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var matches = filtered.ToList();
        var totalCount = matches.Count;
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)normalizedPageSize);
        var normalizedPage = Math.Clamp(page, 1, totalPages);

        var pageItems = matches
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToList();

        return Task.FromResult(new StockPageResult(pageItems, totalCount, normalizedPage, normalizedPageSize));
    }

    public Task<StockItem?> UpdateStockAsync(
        StockItemUpdate update,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(update);

        var index = _items.FindIndex(item => item.Id == update.Id);
        if (index < 0)
        {
            return Task.FromResult<StockItem?>(null);
        }

        var existing = _items[index];
        var updated = existing with
        {
            ProductName = update.ProductName.Trim(),
            Category = update.Category.Trim(),
            Price = update.Price,
            Piece = update.Piece,
        };

        _items[index] = updated;
        return Task.FromResult<StockItem?>(updated);
    }

    public Task<bool> DeleteStockAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var index = _items.FindIndex(item => item.Id == id);
        if (index < 0)
        {
            return Task.FromResult(false);
        }

        _items.RemoveAt(index);
        return Task.FromResult(true);
    }

    private static List<StockItem> CreateSeedItems()
    {
        var items = new List<StockItem>(SeedCount);
        for (var i = 0; i < SeedCount; i++)
        {
            var template = Templates[i % Templates.Length];
            var batch = i / Templates.Length;
            var name = batch == 0 ? template.ProductName : $"{template.ProductName} #{batch + 1}";
            var piece = Math.Max(1, template.Piece - (batch * 3));
            items.Add(new StockItem(
                Id: i + 1,
                ProductName: name,
                Category: template.Category,
                Price: template.Price,
                Piece: piece,
                IconClass: template.IconClass,
                AvailableColors: template.AvailableColors));
        }

        return items;
    }

    private sealed record StockTemplate(
        string ProductName,
        string Category,
        decimal Price,
        int Piece,
        string IconClass,
        IReadOnlyList<StockColorOption> AvailableColors);
}
