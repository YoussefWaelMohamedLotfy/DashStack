using DashStack.Blazor.Features.Table.Models;

namespace DashStack.Blazor.Features.Table.Services;

public interface ITableShowcaseService
{
    Task<TableShowcaseSnapshot> GetTableDataAsync(CancellationToken cancellationToken = default);

    Task<bool> DeleteProductAsync(string productId, CancellationToken cancellationToken = default);

    Task<bool> UpdateProductAsync(
        string productId,
        string productName,
        decimal price,
        int pieces,
        CancellationToken cancellationToken = default);
}
