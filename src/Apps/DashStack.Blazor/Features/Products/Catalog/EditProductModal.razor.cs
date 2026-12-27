using DashStack.Blazor.Features.Products.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.Products.Catalog;

public partial class EditProductModal : IAsyncDisposable
{
    private readonly string _trapId = $"edit-product-modal-{Guid.NewGuid():N}";
    private ElementReference _dialogRef;
    private Task<IJSObjectReference>? _focusModuleTask;
    private int _modalGeneration;
    private bool _wasOpen;
    private bool _wasSaving;
    private bool _backdropPointerDown;
    private bool _pendingFocus;
    private bool _pendingRestore;
    private bool _pendingSavingFocus;
    private bool _pendingResumeFocus;
    private bool _disposed;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public ProductEditModel? Model { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter]
    public string? ErrorMessage { get; set; }

    [Parameter]
    public EventCallback<ProductEditModel> OnSave { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    protected override void OnParametersSet()
    {
        var isOpen = Model is not null;
        if (isOpen && !_wasOpen)
        {
            _modalGeneration++;
            _backdropPointerDown = false;
            _pendingFocus = true;
            _pendingRestore = false;
            _pendingSavingFocus = false;
            _pendingResumeFocus = false;
        }
        else if (!isOpen && _wasOpen)
        {
            _modalGeneration++;
            _backdropPointerDown = false;
            _pendingRestore = true;
            _pendingFocus = false;
            _pendingSavingFocus = false;
            _pendingResumeFocus = false;
        }
        else if (isOpen && IsSaving && !_wasSaving)
        {
            _pendingSavingFocus = true;
            _pendingResumeFocus = false;
        }
        else if (isOpen && !IsSaving && _wasSaving)
        {
            _pendingResumeFocus = true;
            _pendingSavingFocus = false;
        }

        _wasOpen = isOpen;
        _wasSaving = isOpen && IsSaving;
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
            await ActivateFocusTrapAsync(_modalGeneration);
        }
        else if (_pendingRestore && Model is null)
        {
            _pendingRestore = false;
            await DeactivateFocusTrapAsync(restoreFocus: true, _modalGeneration);
        }
        else if (_pendingSavingFocus && Model is not null)
        {
            _pendingSavingFocus = false;
            await InvokeFocusHelperAsync("focusDialog", _modalGeneration);
        }
        else if (_pendingResumeFocus && Model is not null)
        {
            _pendingResumeFocus = false;
            await InvokeFocusHelperAsync("focusFirstInputOrDialog", _modalGeneration);
        }
    }

    private async Task ActivateFocusTrapAsync(int generation)
    {
        try
        {
            _focusModuleTask ??= JsRuntime
                .InvokeAsync<IJSObjectReference>(
                    "import",
                    "./Features/Products/Catalog/EditProductModal.razor.js")
                .AsTask();

            var module = await _focusModuleTask;
            if (_disposed || !_wasOpen || Model is null || generation != _modalGeneration)
            {
                return;
            }

            await module.InvokeVoidAsync("activateFocusTrap", _trapId, _dialogRef);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
        {
            // Reset failed import task so a later open can retry, unless disposed.
            if (!_disposed && _focusModuleTask is { IsFaulted: true } or { IsCanceled: true })
            {
                _focusModuleTask = null;
            }
        }
    }

    private async Task DeactivateFocusTrapAsync(bool restoreFocus, int generation)
    {
        if (_focusModuleTask is null)
        {
            return;
        }

        try
        {
            var module = await _focusModuleTask;
            if (_disposed || _wasOpen || Model is not null || generation != _modalGeneration)
            {
                return;
            }

            await module.InvokeVoidAsync("deactivateFocusTrap", _trapId, restoreFocus);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task InvokeFocusHelperAsync(string functionName, int generation)
    {
        if (_focusModuleTask is null)
        {
            return;
        }

        try
        {
            var module = await _focusModuleTask;
            if (_disposed || !_wasOpen || Model is null || generation != _modalGeneration)
            {
                return;
            }

            await module.InvokeVoidAsync(functionName, _dialogRef);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task HandleSubmitAsync()
    {
        if (Model is not null && !IsSaving)
        {
            await OnSave.InvokeAsync(Model);
        }
    }

    private Task HandleCancelAsync() => IsSaving ? Task.CompletedTask : OnCancel.InvokeAsync();

    private void HandleBackdropPointerDown()
    {
        _backdropPointerDown = !IsSaving;
    }

    private Task HandleBackdropClickAsync()
    {
        var shouldClose = _backdropPointerDown && !IsSaving;
        _backdropPointerDown = false;
        return shouldClose ? OnCancel.InvokeAsync() : Task.CompletedTask;
    }

    private async Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        if (!IsSaving && string.Equals(e.Key, "Escape", StringComparison.Ordinal))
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
        var moduleTask = _focusModuleTask;
        _focusModuleTask = null;

        if (moduleTask is not null)
        {
            try
            {
                var module = await moduleTask;
                try
                {
                    await module.InvokeVoidAsync("deactivateFocusTrap", _trapId, false);
                }
                catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
                {
                    // Ignore interop failures during circuit teardown.
                }

                await module.DisposeAsync();
            }
            catch (Exception ex) when (ex is JSException or JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
            {
                // Ignore interop failures during circuit teardown.
            }
        }

        GC.SuppressFinalize(this);
    }
}
