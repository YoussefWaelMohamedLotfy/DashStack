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
    private bool IsErrorFeedback { get; set; }
    private bool IsBusy { get; set; }
    private bool IsEditNameInvalid { get; set; }
    private bool IsEditPriceInvalid { get; set; }
    private bool IsEditPiecesInvalid { get; set; }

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
        if (IsBusy)
        {
            return;
        }

        EditingProductId = null;
        ClearEditValidation();
        PendingDeleteProductId = productId;
    }

    private void CancelDelete()
    {
        if (IsBusy)
        {
            return;
        }

        PendingDeleteProductId = null;
    }

    private async Task ConfirmDeleteAsync(ProductStockRow product)
    {
        if (IsBusy)
        {
            return;
        }

        ClearFeedback();

        if (OnDeleteProduct is null)
        {
            PendingDeleteProductId = null;
            SetErrorFeedback($"Unable to delete \"{product.ProductName}\".");
            return;
        }

        IsBusy = true;
        try
        {
            bool deleted = await OnDeleteProduct(product.Id);
            PendingDeleteProductId = null;
            if (deleted)
            {
                SetSuccessFeedback($"Deleted \"{product.ProductName}\" from product stock.");
            }
            else
            {
                SetErrorFeedback($"Failed to delete \"{product.ProductName}\". Please try again.");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BeginEdit(ProductStockRow product)
    {
        if (IsBusy)
        {
            return;
        }

        PendingDeleteProductId = null;
        EditingProductId = product.Id;
        EditName = product.ProductName;
        EditPrice = product.Price;
        EditPieces = product.Pieces;
        ClearEditValidation();
    }

    private void CancelEdit()
    {
        if (IsBusy)
        {
            return;
        }

        EditingProductId = null;
        ClearEditValidation();
    }

    private async Task SaveEditAsync(string productId)
    {
        if (IsBusy)
        {
            return;
        }

        ClearFeedback();

        IsEditNameInvalid = string.IsNullOrWhiteSpace(EditName);
        IsEditPriceInvalid = EditPrice < 0m;
        IsEditPiecesInvalid = EditPieces < 0;

        if (IsEditNameInvalid || IsEditPriceInvalid || IsEditPiecesInvalid)
        {
            SetErrorFeedback(BuildValidationMessage());
            return;
        }

        if (OnUpdateProduct is null)
        {
            SetErrorFeedback("Unable to save product changes.");
            return;
        }

        IsBusy = true;
        try
        {
            string trimmedName = EditName.Trim();
            bool updated = await OnUpdateProduct(new ProductUpdateRequest(productId, trimmedName, EditPrice, EditPieces));
            if (updated)
            {
                EditingProductId = null;
                ClearEditValidation();
                SetSuccessFeedback($"Updated \"{trimmedName}\".");
            }
            else
            {
                SetErrorFeedback($"Failed to update \"{trimmedName}\". Please try again.");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void DismissFeedback()
    {
        ClearFeedback();
    }

    private void ClearFeedback()
    {
        FeedbackMessage = null;
        IsErrorFeedback = false;
    }

    private void SetSuccessFeedback(string message)
    {
        FeedbackMessage = message;
        IsErrorFeedback = false;
    }

    private void SetErrorFeedback(string message)
    {
        FeedbackMessage = message;
        IsErrorFeedback = true;
    }

    private void ClearEditValidation()
    {
        IsEditNameInvalid = false;
        IsEditPriceInvalid = false;
        IsEditPiecesInvalid = false;
    }

    private string BuildValidationMessage()
    {
        List<string> issues = [];
        if (IsEditNameInvalid)
        {
            issues.Add("product name is required");
        }

        if (IsEditPriceInvalid)
        {
            issues.Add("price must be 0 or greater");
        }

        if (IsEditPiecesInvalid)
        {
            issues.Add("pieces must be 0 or greater");
        }

        return $"Cannot save product: {string.Join(", ", issues)}.";
    }

    private static string FormatCurrency(decimal price) =>
        price.ToString("$#,0.00", CultureInfo.InvariantCulture);

    private static string GetColorsAriaLabel(ProductStockRow product) =>
        $"Available colors for {product.ProductName}: {string.Join(", ", product.AvailableColors.Select(c => c.Name))}";
}
