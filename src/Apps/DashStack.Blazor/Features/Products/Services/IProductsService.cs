using DashStack.Blazor.Features.Products.Models;

namespace DashStack.Blazor.Features.Products.Services;

public interface IProductsService
{
    Task<ProductsSnapshot> GetProductsAsync(CancellationToken cancellationToken = default);

    Task<ProductItem> ToggleFavoriteAsync(string productId, CancellationToken cancellationToken = default);

    Task<ProductItem> UpdateProductAsync(ProductEditModel model, CancellationToken cancellationToken = default);
}
