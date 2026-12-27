namespace DashStack.Blazor.Features.ProductStock.Models;

public sealed record StockColorOption(
    string Name,
    string HexColor);

public sealed record StockItem(
    int Id,
    string ProductName,
    string Category,
    decimal Price,
    int Piece,
    string IconClass,
    IReadOnlyList<StockColorOption> AvailableColors);

public sealed record StockItemUpdate(
    int Id,
    string ProductName,
    string Category,
    decimal Price,
    int Piece);

public sealed record StockPageResult(
    IReadOnlyList<StockItem> Items,
    int TotalCount,
    int Page,
    int PageSize);
