namespace DashStack.Blazor.Features.Table.Models;

public enum OrderStatus
{
    Completed,
    Processing,
    Rejected,
    OnHold,
    InTransit,
}

public sealed record OrderListRow(
    string Id,
    string CustomerName,
    string Address,
    string DateText,
    string Type,
    OrderStatus Status);

public sealed record ProductColorOption(
    string Name,
    string HexColor);

public sealed record ProductStockRow(
    string Id,
    string ProductName,
    string ProductIconClass,
    string Category,
    decimal Price,
    int Pieces,
    IReadOnlyList<ProductColorOption> AvailableColors);

public sealed record TableShowcaseSnapshot(
    IReadOnlyList<OrderListRow> Orders,
    IReadOnlyList<ProductStockRow> Products);

public sealed record ProductUpdateRequest(
    string ProductId,
    string ProductName,
    decimal Price,
    int Pieces);
