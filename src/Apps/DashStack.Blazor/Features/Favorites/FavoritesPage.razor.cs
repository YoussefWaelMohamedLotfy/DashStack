using System.Globalization;

using DashStack.Blazor.Features.Favorites.Models;
using DashStack.Blazor.Features.Favorites.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.Favorites;

public partial class FavoritesPage : IDisposable, IAsyncDisposable
{
    private readonly Lock _lifecycleLock = new();
    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _disposeCts = new();
    private Task _mutationQueue = Task.CompletedTask;
    private long _stateVersion;
    private bool _disposed;

    private ElementReference _editDialogRef;
    private bool _pendingFocusTrap;
    private bool _pendingFocusRestore;
    private bool _modalOpened;

    [Inject]
    private IFavoritesService FavoritesService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private IReadOnlyList<FavoriteProduct> AllProducts { get; set; } = [];
    private IReadOnlyList<FavoriteProduct> VisibleFavorites { get; set; } = [];
    private bool IsLoaded { get; set; }
    private bool LoadFailed { get; set; }
    private string? StatusMessage { get; set; }
    private bool IsStatusError { get; set; }

    private FavoriteProduct? EditingProduct { get; set; }
    private string EditName { get; set; } = string.Empty;
    private string EditPriceInput { get; set; } = string.Empty;
    private string? EditError { get; set; }
    private bool IsSaving { get; set; }

    private int RemovedCount => AllProducts.Count - VisibleFavorites.Count;

    protected override async Task OnInitializedAsync()
    {
        await LoadFavoritesAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_pendingFocusTrap && EditingProduct is not null)
        {
            _pendingFocusTrap = false;
            var shouldOpen = false;
            lock (_lifecycleLock)
            {
                if (!_disposed)
                {
                    _modalOpened = true;
                    shouldOpen = true;
                }
            }

            if (shouldOpen)
            {
                await InvokeModalInteropAsync("dashStackModal.open", _editDialogRef);
            }
        }
        else if (_pendingFocusRestore && EditingProduct is null)
        {
            _pendingFocusRestore = false;
            lock (_lifecycleLock)
            {
                _modalOpened = false;
            }

            await InvokeModalInteropAsync("dashStackModal.close");
        }
    }

    private async Task LoadFavoritesAsync()
    {
        var token = await BeginReadAsync();
        if (token is null || token.Value.IsCancellationRequested)
        {
            return;
        }

        var loadVersion = Volatile.Read(ref _stateVersion);
        try
        {
            var products = await FavoritesService.GetFavoritesAsync(token.Value);
            if (!token.Value.IsCancellationRequested && Volatile.Read(ref _stateVersion) == loadVersion)
            {
                SetProducts(products);
                LoadFailed = false;
                if (IsStatusError)
                {
                    SetStatus(null, isError: false);
                }

                IsLoaded = true;
            }
        }
        catch (OperationCanceledException) when (token.Value.IsCancellationRequested)
        {
            // Superseded by a newer read or component disposal.
        }
        catch (Exception ex) when (IsServiceException(ex))
        {
            if (!token.Value.IsCancellationRequested && Volatile.Read(ref _stateVersion) == loadVersion)
            {
                LoadFailed = true;
                SetStatus("Unable to load favorites. Please try again.", isError: true);
                IsLoaded = true;
            }
        }
    }

    private Task ToggleFavoriteAsync(string productId) =>
        RunMutationAsync(async token =>
        {
            try
            {
                var updated = await FavoritesService.ToggleFavoriteAsync(productId, token);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                Interlocked.Increment(ref _stateVersion);
                SetProducts(ReplaceProduct(AllProducts, updated));
                SetStatus(
                    updated.IsFavorite
                        ? $"Restored {updated.Name} to favorites."
                        : $"Removed {updated.Name} from favorites.",
                    isError: false);

                if (EditingProduct is not null && string.Equals(EditingProduct.Id, productId, StringComparison.Ordinal))
                {
                    CloseEditDialog();
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Component was disposed while the mutation was in flight.
            }
            catch (Exception ex) when (IsServiceException(ex))
            {
                if (!token.IsCancellationRequested)
                {
                    SetStatus(
                        ex is KeyNotFoundException
                            ? "This product is no longer available."
                            : "Unable to update favorite status. Please try again.",
                        isError: true);
                }
            }
        });

    private Task RestoreDefaultsAsync() =>
        RunMutationAsync(async token =>
        {
            try
            {
                var restored = await FavoritesService.RestoreDefaultsAsync(token);
                if (!token.IsCancellationRequested)
                {
                    Interlocked.Increment(ref _stateVersion);
                    SetProducts(restored);
                    LoadFailed = false;
                    SetStatus("Default favorites restored.", isError: false);
                    CloseEditDialog();
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // Component was disposed while the mutation was in flight.
            }
            catch (Exception ex) when (IsServiceException(ex))
            {
                if (!token.IsCancellationRequested)
                {
                    SetStatus("Unable to restore default favorites. Please try again.", isError: true);
                }
            }
        });

    private void OpenEditDialog(FavoriteProduct product)
    {
        EditingProduct = product;
        EditName = product.Name;
        EditPriceInput = product.Price.ToString("0.00", CultureInfo.InvariantCulture);
        EditError = null;
        _pendingFocusRestore = false;
        _pendingFocusTrap = true;
    }

    private void CloseEditDialog()
    {
        var wasOpen = EditingProduct is not null;
        EditingProduct = null;
        EditName = string.Empty;
        EditPriceInput = string.Empty;
        EditError = null;
        _pendingFocusTrap = false;
        if (wasOpen)
        {
            _pendingFocusRestore = true;
        }
    }

    private void HandleDialogKeyDown(KeyboardEventArgs args)
    {
        if (string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            CloseEditDialog();
        }
    }

    private async Task SaveEditAsync()
    {
        if (IsSaving || EditingProduct is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(EditName))
        {
            EditError = "Product name is required.";
            return;
        }

        const NumberStyles priceNumberStyles = NumberStyles.AllowLeadingSign
            | NumberStyles.AllowDecimalPoint
            | NumberStyles.AllowLeadingWhite
            | NumberStyles.AllowTrailingWhite;
        if (!decimal.TryParse(EditPriceInput, priceNumberStyles, CultureInfo.InvariantCulture, out var price))
        {
            EditError = "Price must be a valid number.";
            return;
        }

        if (price < 0m)
        {
            EditError = "Price must be zero or greater.";
            return;
        }

        var productId = EditingProduct.Id;
        var name = EditName;

        EditError = null;
        IsSaving = true;
        try
        {
            await RunMutationAsync(async token =>
            {
                if (EditingProduct is null ||
                    !string.Equals(EditingProduct.Id, productId, StringComparison.Ordinal))
                {
                    return;
                }

                try
                {
                    var updated = await FavoritesService.UpdateProductAsync(
                        productId,
                        name,
                        price,
                        token);

                    if (!token.IsCancellationRequested)
                    {
                        Interlocked.Increment(ref _stateVersion);
                        SetProducts(ReplaceProduct(AllProducts, updated));
                        SetStatus($"Updated {updated.Name}.", isError: false);
                        if (EditingProduct is not null &&
                            string.Equals(EditingProduct.Id, productId, StringComparison.Ordinal))
                        {
                            CloseEditDialog();
                        }
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    // Component was disposed while the mutation was in flight.
                }
                catch (Exception ex) when (IsServiceException(ex))
                {
                    if (!token.IsCancellationRequested)
                    {
                        EditError = ex switch
                        {
                            KeyNotFoundException => "This product is no longer available.",
                            ArgumentException => ex.Message,
                            _ => "Unable to save product changes. Please try again.",
                        };
                    }
                }
            });
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task<CancellationToken?> BeginReadAsync()
    {
        CancellationTokenSource cts;
        CancellationTokenSource? previousCts;
        lock (_lifecycleLock)
        {
            if (_disposed)
            {
                return null;
            }

            cts = new CancellationTokenSource();
            previousCts = _loadCts;
            _loadCts = cts;
        }

        if (previousCts is not null)
        {
            try
            {
                await previousCts.CancelAsync();
            }
            finally
            {
                previousCts.Dispose();
            }
        }

        lock (_lifecycleLock)
        {
            return _disposed || !ReferenceEquals(_loadCts, cts) ? null : cts.Token;
        }
    }

    private async Task RunMutationAsync(Func<CancellationToken, Task> mutation)
    {
        Task previous;
        TaskCompletionSource completion;
        CancellationToken token;
        lock (_lifecycleLock)
        {
            if (_disposed || _disposeCts is null)
            {
                return;
            }

            token = _disposeCts.Token;
            previous = _mutationQueue;
            completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _mutationQueue = completion.Task;
        }

        try
        {
            await previous;
            if (token.IsCancellationRequested)
            {
                return;
            }

            await mutation(token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while the mutation was queued or in flight.
        }
        finally
        {
            completion.TrySetResult();
        }
    }

    private async Task InvokeModalInteropAsync(string identifier, params object?[] args)
    {
        try
        {
            await JsRuntime.InvokeVoidAsync(identifier, args);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private void SetStatus(string? message, bool isError)
    {
        StatusMessage = message;
        IsStatusError = isError;
    }

    private void SetProducts(IReadOnlyList<FavoriteProduct> products)
    {
        AllProducts = products;
        VisibleFavorites = [.. products.Where(product => product.IsFavorite)];
    }

    private static bool IsServiceException(Exception ex) =>
        ex is KeyNotFoundException
            or ArgumentException
            or HttpRequestException
            or InvalidOperationException
            or TimeoutException;

    private static FavoriteProduct[] ReplaceProduct(
        IReadOnlyList<FavoriteProduct> products,
        FavoriteProduct updated)
    {
        var next = new FavoriteProduct[products.Count];
        for (var i = 0; i < products.Count; i++)
        {
            next[i] = string.Equals(products[i].Id, updated.Id, StringComparison.Ordinal)
                ? updated
                : products[i];
        }

        return next;
    }

    private static void CancelAndDispose(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        try
        {
            cts.Cancel();
        }
        finally
        {
            cts.Dispose();
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        bool shouldCloseModal;
        lock (_lifecycleLock)
        {
            shouldCloseModal = _modalOpened;
            _modalOpened = false;
        }

        Dispose(disposing: true);

        if (shouldCloseModal)
        {
            await InvokeModalInteropAsync("dashStackModal.close");
        }

        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        CancellationTokenSource? loadCts;
        CancellationTokenSource? disposeCts;
        lock (_lifecycleLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            loadCts = _loadCts;
            _loadCts = null;
            disposeCts = _disposeCts;
            _disposeCts = null;
        }

        CancelAndDispose(loadCts);
        CancelAndDispose(disposeCts);
    }
}
