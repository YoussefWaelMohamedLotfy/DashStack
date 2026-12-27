using System.Globalization;

using DashStack.Blazor.Features.ProductStock.Models;
using DashStack.Blazor.Features.ProductStock.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DashStack.Blazor.Features.ProductStock;

public partial class ProductStockPage : IDisposable
{
    private const int DefaultPageSize = 9;

    private CancellationTokenSource? _loadCts;

    [Inject]
    private IStockService StockService { get; set; } = default!;

    private string SearchQuery { get; set; } = string.Empty;
    private int CurrentPage { get; set; } = 1;
    private StockPageResult? CurrentPageResult { get; set; }

    private StockItem? EditingItem { get; set; }
    private string EditProductName { get; set; } = string.Empty;
    private string EditCategory { get; set; } = string.Empty;
    private decimal EditPrice { get; set; }
    private int EditPiece { get; set; }
    private string? EditErrorMessage { get; set; }

    private StockItem? DeletingItem { get; set; }

    private int TotalPages =>
        CurrentPageResult is null || CurrentPageResult.TotalCount == 0
            ? 1
            : (int)Math.Ceiling(CurrentPageResult.TotalCount / (double)CurrentPageResult.PageSize);

    private bool CanGoPrevious => CurrentPage > 1;
    private bool CanGoNext => CurrentPage < TotalPages;

    private string PaginationSummary
    {
        get
        {
            if (CurrentPageResult is null || CurrentPageResult.TotalCount == 0)
            {
                return "Showing 0 of 0";
            }

            var start = ((CurrentPageResult.Page - 1) * CurrentPageResult.PageSize) + 1;
            var end = Math.Min(start + CurrentPageResult.Items.Count - 1, CurrentPageResult.TotalCount);
            return string.Format(
                CultureInfo.InvariantCulture,
                "Showing {0}-{1:D2} of {2}",
                start,
                end,
                CurrentPageResult.TotalCount);
        }
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadStockAsync(SearchQuery, CurrentPage);
    }

    private async Task HandleSearchInputAsync(ChangeEventArgs e)
    {
        SearchQuery = e.Value?.ToString() ?? string.Empty;
        CurrentPage = 1;
        await LoadStockAsync(SearchQuery, CurrentPage);
    }

    private async Task GoToPreviousPageAsync()
    {
        if (!CanGoPrevious)
        {
            return;
        }

        await LoadStockAsync(SearchQuery, CurrentPage - 1);
    }

    private async Task GoToNextPageAsync()
    {
        if (!CanGoNext)
        {
            return;
        }

        await LoadStockAsync(SearchQuery, CurrentPage + 1);
    }

    private void OpenEditModal(StockItem item)
    {
        DeletingItem = null;
        EditingItem = item;
        EditProductName = item.ProductName;
        EditCategory = item.Category;
        EditPrice = item.Price;
        EditPiece = item.Piece;
        EditErrorMessage = null;
    }

    private void CloseEditModal()
    {
        EditingItem = null;
        EditErrorMessage = null;
    }

    private async Task SaveEditAsync()
    {
        if (EditingItem is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(EditProductName))
        {
            EditErrorMessage = "Product name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(EditCategory))
        {
            EditErrorMessage = "Category is required.";
            return;
        }

        if (EditPrice < 0m)
        {
            EditErrorMessage = "Price must be zero or greater.";
            return;
        }

        if (EditPiece < 0)
        {
            EditErrorMessage = "Piece count must be zero or greater.";
            return;
        }

        var update = new StockItemUpdate(
            Id: EditingItem.Id,
            ProductName: EditProductName.Trim(),
            Category: EditCategory.Trim(),
            Price: EditPrice,
            Piece: EditPiece);

        await StockService.UpdateStockAsync(update, CancellationToken.None);
        EditingItem = null;
        EditErrorMessage = null;
        await LoadStockAsync(SearchQuery, CurrentPage);
    }

    private void OpenDeleteModal(StockItem item)
    {
        EditingItem = null;
        DeletingItem = item;
    }

    private void CloseDeleteModal()
    {
        DeletingItem = null;
    }

    private async Task ConfirmDeleteAsync()
    {
        if (DeletingItem is null)
        {
            return;
        }

        var id = DeletingItem.Id;
        DeletingItem = null;
        await StockService.DeleteStockAsync(id, CancellationToken.None);
        await LoadStockAsync(SearchQuery, CurrentPage);
    }

    private void HandleModalKeyDown(KeyboardEventArgs e)
    {
        if (!string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            return;
        }

        if (EditingItem is not null)
        {
            CloseEditModal();
        }
        else if (DeletingItem is not null)
        {
            CloseDeleteModal();
        }
    }

    private async Task LoadStockAsync(string query, int page)
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var result = await StockService.GetStockAsync(query, page, DefaultPageSize, token);
            if (!token.IsCancellationRequested)
            {
                CurrentPageResult = result;
                CurrentPage = result.Page;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer query or component disposal.
        }
    }

    private static string FormatPrice(decimal price) =>
        price.ToString("$#,0.00", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        var cts = Interlocked.Exchange(ref _loadCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
