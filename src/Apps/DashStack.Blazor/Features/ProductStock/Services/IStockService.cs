using DashStack.Blazor.Features.ProductStock.Models;

namespace DashStack.Blazor.Features.ProductStock.Services;

public interface IStockService
{
    Task<StockPageResult> GetStockAsync(
        string? searchQuery,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<StockItem?> UpdateStockAsync(
        StockItemUpdate update,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteStockAsync(
        int id,
        CancellationToken cancellationToken = default);
}
