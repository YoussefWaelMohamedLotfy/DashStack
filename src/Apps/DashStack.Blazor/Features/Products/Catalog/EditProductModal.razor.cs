using DashStack.Blazor.Features.Products.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.Products.Catalog;

public partial class EditProductModal : IAsyncDisposable
{
    private readonly string _trapId = $"edit-product-modal-{Guid.NewGuid():N}";
    private ElementReference _dialogRef;
    private IJSObjectReference? _focusModule;
    private bool _wasOpen;
    private bool _pendingFocus;
    private bool _pendingRestore;
    private bool _disposed;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public ProductEditModel? Model { get; set; }

    [Parameter]
    public EventCallback<ProductEditModel> OnSave { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    protected override void OnParametersSet()
    {
        var isOpen = Model is not null;
        if (isOpen && !_wasOpen)
        {
            _pendingFocus = true;
            _pendingRestore = false;
        }
        else if (!isOpen && _wasOpen)
        {
            _pendingRestore = true;
            _pendingFocus = false;
        }

        _wasOpen = isOpen;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
        {
            return;
        }

        if (_pendingFocus && Model is not null)
        {
            _pendingFocus = false;
            await ActivateFocusTrapAsync();
        }
        else if (_pendingRestore && Model is null)
        {
            _pendingRestore = false;
            await DeactivateFocusTrapAsync(restoreFocus: true);
        }
    }

    private async Task ActivateFocusTrapAsync()
    {
        try
        {
            if (_focusModule is null)
            {
                var module = await JsRuntime.InvokeAsync<IJSObjectReference>(
                    "import",
                    "./Features/Products/Catalog/EditProductModal.razor.js");
                if (_disposed)
                {
                    await module.DisposeAsync();
                    return;
                }

                _focusModule = module;
            }

            if (!_disposed)
            {
                await _focusModule.InvokeVoidAsync("activateFocusTrap", _trapId, _dialogRef);
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task DeactivateFocusTrapAsync(bool restoreFocus)
    {
        if (_focusModule is null)
        {
            return;
        }

        try
        {
            await _focusModule.InvokeVoidAsync("deactivateFocusTrap", _trapId, restoreFocus);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task HandleSubmitAsync()
    {
        if (Model is not null)
        {
            await OnSave.InvokeAsync(Model);
        }
    }

    private Task HandleCancelAsync() => OnCancel.InvokeAsync();

    private Task HandleBackdropClickAsync() => OnCancel.InvokeAsync();

    private async Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            await OnCancel.InvokeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_focusModule is not null)
        {
            await DeactivateFocusTrapAsync(restoreFocus: false);
            try
            {
                await _focusModule.DisposeAsync();
            }
            catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
            {
                // Ignore interop failures during circuit teardown.
            }

            _focusModule = null;
        }

        GC.SuppressFinalize(this);
    }
}
