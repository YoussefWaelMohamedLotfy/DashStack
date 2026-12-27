using System.Globalization;

using DashStack.Blazor.Features.Table.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Table.Overview;

public partial class ProductStockSection
{
    [Parameter, EditorRequired]
    public IReadOnlyList<ProductStockRow> Products { get; set; } = [];

    [Parameter]
    public Func<string, Task<bool>>? OnDeleteProduct { get; set; }

    [Parameter]
    public Func<ProductUpdateRequest, Task<bool>>? OnUpdateProduct { get; set; }

    private string SearchQuery { get; set; } = string.Empty;
    private string? PendingDeleteProductId { get; set; }
    private string? EditingProductId { get; set; }
    private string EditName { get; set; } = string.Empty;
    private decimal EditPrice { get; set; }
    private int EditPieces { get; set; }
    private string? FeedbackMessage { get; set; }

    private IReadOnlyList<ProductStockRow> GetFilteredProducts() => [.. Products.Where(MatchesSearch)];

    private bool MatchesSearch(ProductStockRow product)
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            return true;
        }

        string query = SearchQuery.Trim();
        return product.ProductName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || product.Category.Contains(query, StringComparison.OrdinalIgnoreCase)
            || product.AvailableColors.Any(c => c.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    private void HandleSearchInput(ChangeEventArgs e)
    {
        SearchQuery = e.Value?.ToString() ?? string.Empty;
    }

    private void RequestDelete(string productId)
    {
        EditingProductId = null;
        PendingDeleteProductId = productId;
    }

    private void CancelDelete()
    {
        PendingDeleteProductId = null;
    }

    private async Task ConfirmDeleteAsync(ProductStockRow product)
    {
        PendingDeleteProductId = null;
        if (OnDeleteProduct is null)
        {
            return;
        }

        bool deleted = await OnDeleteProduct(product.Id);
        if (deleted)
        {
            FeedbackMessage = $"Deleted \"{product.ProductName}\" from product stock.";
        }
    }

    private void BeginEdit(ProductStockRow product)
    {
        PendingDeleteProductId = null;
        EditingProductId = product.Id;
        EditName = product.ProductName;
        EditPrice = product.Price;
        EditPieces = product.Pieces;
    }

    private void CancelEdit()
    {
        EditingProductId = null;
    }

    private async Task SaveEditAsync(string productId)
    {
        if (OnUpdateProduct is null || string.IsNullOrWhiteSpace(EditName) || EditPrice < 0m || EditPieces < 0)
        {
            return;
        }

        string trimmedName = EditName.Trim();
        bool updated = await OnUpdateProduct(new ProductUpdateRequest(productId, trimmedName, EditPrice, EditPieces));
        if (updated)
        {
            EditingProductId = null;
            FeedbackMessage = $"Updated \"{trimmedName}\".";
        }
    }

    private void DismissFeedback()
    {
        FeedbackMessage = null;
    }

    private static string FormatCurrency(decimal price) =>
        price.ToString("$#,0.00", CultureInfo.InvariantCulture);

    private static string GetColorsAriaLabel(ProductStockRow product) =>
        $"Available colors for {product.ProductName}: {string.Join(", ", product.AvailableColors.Select(c => c.Name))}";
}
