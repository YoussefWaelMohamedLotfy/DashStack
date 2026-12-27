using System.Globalization;

using DashStack.Blazor.Features.ProductStock.Models;
using DashStack.Blazor.Features.ProductStock.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.ProductStock;

public partial class ProductStockPage : IDisposable
{
    private const int DefaultPageSize = 9;

    private readonly Dictionary<int, ElementReference> _editButtonRefs = [];
    private readonly Dictionary<int, ElementReference> _deleteButtonRefs = [];

    private readonly CancellationTokenSource _disposeCts = new();
    private CancellationTokenSource? _loadCts;
    private int _disposed;

    private ElementReference _searchInputRef;
    private ElementReference _editModalRef;
    private ElementReference _editNameInputRef;
    private ElementReference _deleteModalRef;
    private ElementReference _deleteCancelButtonRef;
    private ElementReference? _lastTriggerRef;
    private int? _lastTriggerItemId;
    private PendingFocusAction _pendingFocusAction;

    [Inject]
    private IStockService StockService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private string SearchQuery { get; set; } = string.Empty;
    private int CurrentPage { get; set; } = 1;
    private StockPageResult? CurrentPageResult { get; set; }

    private StockItem? EditingItem { get; set; }
    private string EditProductName { get; set; } = string.Empty;
    private string EditCategory { get; set; } = string.Empty;
    private decimal EditPrice { get; set; }
    private int EditPiece { get; set; }
    private string? EditErrorMessage { get; set; }
    private bool IsSaving { get; set; }

    private StockItem? DeletingItem { get; set; }
    private string? DeleteErrorMessage { get; set; }
    private bool IsDeleting { get; set; }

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

    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (IsDisposed || _pendingFocusAction == PendingFocusAction.None)
        {
            return;
        }

        var action = _pendingFocusAction;
        _pendingFocusAction = PendingFocusAction.None;
        var token = GetDisposeToken();

        try
        {
            switch (action)
            {
                case PendingFocusAction.EditModal when EditingItem is not null:
                    await JsRuntime.InvokeVoidAsync("dashStackModal.trapFocus", token, _editModalRef);
                    await _editNameInputRef.FocusAsync();
                    break;

                case PendingFocusAction.DeleteModal when DeletingItem is not null:
                    await JsRuntime.InvokeVoidAsync("dashStackModal.trapFocus", token, _deleteModalRef);
                    await _deleteCancelButtonRef.FocusAsync();
                    break;

                case PendingFocusAction.RestoreTrigger:
                    await JsRuntime.InvokeVoidAsync("dashStackModal.releaseFocus", token);
                    if (_lastTriggerRef is { } triggerRef &&
                        _lastTriggerItemId is { } triggerItemId &&
                        CurrentPageResult?.Items.Any(item => item.Id == triggerItemId) == true)
                    {
                        await triggerRef.FocusAsync();
                    }
                    else
                    {
                        await _searchInputRef.FocusAsync();
                    }

                    _lastTriggerRef = null;
                    _lastTriggerItemId = null;
                    break;

                case PendingFocusAction.RestoreSearch:
                    await JsRuntime.InvokeVoidAsync("dashStackModal.releaseFocus", token);
                    _lastTriggerRef = null;
                    _lastTriggerItemId = null;
                    await _searchInputRef.FocusAsync();
                    break;
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or InvalidOperationException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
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
        if (IsSaving || IsDeleting)
        {
            return;
        }

        _lastTriggerItemId = item.Id;
        _lastTriggerRef = _editButtonRefs.TryGetValue(item.Id, out var btnRef) ? btnRef : null;
        _pendingFocusAction = PendingFocusAction.EditModal;

        DeletingItem = null;
        DeleteErrorMessage = null;
        EditingItem = item;
        EditProductName = item.ProductName;
        EditCategory = item.Category;
        EditPrice = item.Price;
        EditPiece = item.Piece;
        EditErrorMessage = null;
    }

    private void CloseEditModal()
    {
        if (IsSaving)
        {
            return;
        }

        ResetEditModal();
    }

    private void ResetEditModal()
    {
        EditingItem = null;
        EditErrorMessage = null;
        _pendingFocusAction = PendingFocusAction.RestoreTrigger;
    }

    private async Task SaveEditAsync()
    {
        if (EditingItem is null || IsSaving || IsDisposed)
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

        var token = GetDisposeToken();
        if (token.IsCancellationRequested)
        {
            return;
        }

        var update = new StockItemUpdate(
            Id: EditingItem.Id,
            ProductName: EditProductName.Trim(),
            Category: EditCategory.Trim(),
            Price: EditPrice,
            Piece: EditPiece);

        IsSaving = true;
        EditErrorMessage = null;

        try
        {
            var updated = await StockService.UpdateStockAsync(update, token);
            if (IsDisposed || token.IsCancellationRequested)
            {
                return;
            }

            if (updated is null)
            {
                EditErrorMessage = "This product could not be found. It may have been removed.";
                return;
            }

            ResetEditModal();
            await LoadStockAsync(SearchQuery, CurrentPage);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while updating.
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException)
        {
            if (!IsDisposed && !token.IsCancellationRequested)
            {
                EditErrorMessage = "Unable to save changes right now. Please try again.";
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                IsSaving = false;
            }
        }
    }

    private void OpenDeleteModal(StockItem item)
    {
        if (IsSaving || IsDeleting)
        {
            return;
        }

        _lastTriggerItemId = item.Id;
        _lastTriggerRef = _deleteButtonRefs.TryGetValue(item.Id, out var btnRef) ? btnRef : null;
        _pendingFocusAction = PendingFocusAction.DeleteModal;

        EditingItem = null;
        EditErrorMessage = null;
        DeletingItem = item;
        DeleteErrorMessage = null;
    }

    private void CloseDeleteModal()
    {
        if (IsDeleting)
        {
            return;
        }

        ResetDeleteModal(itemDeleted: false);
    }

    private void ResetDeleteModal(bool itemDeleted)
    {
        DeletingItem = null;
        DeleteErrorMessage = null;
        _pendingFocusAction = itemDeleted
            ? PendingFocusAction.RestoreSearch
            : PendingFocusAction.RestoreTrigger;
    }

    private async Task ConfirmDeleteAsync()
    {
        if (DeletingItem is null || IsDeleting || IsDisposed)
        {
            return;
        }

        var token = GetDisposeToken();
        if (token.IsCancellationRequested)
        {
            return;
        }

        var id = DeletingItem.Id;
        IsDeleting = true;
        DeleteErrorMessage = null;

        try
        {
            var deleted = await StockService.DeleteStockAsync(id, token);
            if (IsDisposed || token.IsCancellationRequested)
            {
                return;
            }

            if (!deleted)
            {
                DeleteErrorMessage = "This product could not be deleted. It may have already been removed.";
                return;
            }

            ResetDeleteModal(itemDeleted: true);
            await LoadStockAsync(SearchQuery, CurrentPage);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while deleting.
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException)
        {
            if (!IsDisposed && !token.IsCancellationRequested)
            {
                DeleteErrorMessage = "Unable to delete this product right now. Please try again.";
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                IsDeleting = false;
            }
        }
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
        if (IsDisposed)
        {
            return;
        }

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (IsDisposed || token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var result = await StockService.GetStockAsync(query, page, DefaultPageSize, token);
            if (!IsDisposed && !token.IsCancellationRequested)
            {
                CurrentPageResult = result;
                CurrentPage = result.Page;
                PruneButtonRefs(result.Items);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer query or component disposal.
        }
    }

    private void PruneButtonRefs(IReadOnlyList<StockItem> visibleItems)
    {
        var visibleIds = visibleItems.Select(item => item.Id).ToHashSet();
        foreach (var key in _editButtonRefs.Keys.Where(id => !visibleIds.Contains(id)).ToList())
        {
            _editButtonRefs.Remove(key);
        }

        foreach (var key in _deleteButtonRefs.Keys.Where(id => !visibleIds.Contains(id)).ToList())
        {
            _deleteButtonRefs.Remove(key);
        }
    }

    private CancellationToken GetDisposeToken() =>
        IsDisposed ? new CancellationToken(canceled: true) : _disposeCts.Token;

    private static string FormatPrice(decimal price) =>
        price.ToString("$#,0.00", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        if (loadCts is not null)
        {
            loadCts.Cancel();
            loadCts.Dispose();
        }

        _disposeCts.Cancel();
        _disposeCts.Dispose();
    }

    private enum PendingFocusAction
    {
        None,
        EditModal,
        DeleteModal,
        RestoreTrigger,
        RestoreSearch,
    }
}
