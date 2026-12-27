using DashStack.Blazor.Features.Contact.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.Contact.Overview;

public sealed partial class AddContactModal : IAsyncDisposable
{
    private const string FocusModulePath = "./Features/Contact/Overview/AddContactModal.razor.js";

    private readonly string _instanceId = Guid.NewGuid().ToString("N");
    private IJSObjectReference? _focusModule;
    private ElementReference _dialogRef;
    private InputText? _firstNameInput;
    private bool _wasOpen;
    private bool _pendingActivate;
    private bool _pendingDeactivate;
    private int _disposed;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public bool IsSaving { get; set; }

    [Parameter]
    public string? ErrorMessage { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public EventCallback<NewContactInput> OnSave { get; set; }

    private NewContactInput Input { get; set; } = new();

    protected override void OnParametersSet()
    {
        if (IsOpen && !_wasOpen)
        {
            Input = new NewContactInput();
            _pendingActivate = true;
            _pendingDeactivate = false;
        }
        else if (!IsOpen && _wasOpen)
        {
            _pendingActivate = false;
            _pendingDeactivate = true;
        }

        _wasOpen = IsOpen;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_pendingActivate)
        {
            _pendingActivate = false;
            await ActivateFocusTrapAsync();
        }
        else if (_pendingDeactivate)
        {
            _pendingDeactivate = false;
            await DeactivateFocusTrapAsync();
        }
    }

    private async Task ActivateFocusTrapAsync()
    {
        if (Volatile.Read(ref _disposed) != 0 || !IsOpen)
        {
            return;
        }

        try
        {
            var module = Volatile.Read(ref _focusModule);
            if (module is null)
            {
                var imported = await JsRuntime.InvokeAsync<IJSObjectReference>("import", FocusModulePath);
                var existing = Interlocked.CompareExchange(ref _focusModule, imported, null);
                if (existing is not null)
                {
                    await imported.DisposeAsync();
                    module = existing;
                }
                else
                {
                    module = imported;
                }

                if (Volatile.Read(ref _disposed) != 0)
                {
                    var stale = Interlocked.Exchange(ref _focusModule, null);
                    if (stale is not null)
                    {
                        await stale.DisposeAsync();
                    }

                    return;
                }
            }

            var initialFocus = _firstNameInput?.Element ?? _dialogRef;
            await module.InvokeVoidAsync("activate", _instanceId, _dialogRef, initialFocus);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task DeactivateFocusTrapAsync()
    {
        if (_focusModule is null)
        {
            return;
        }

        try
        {
            await _focusModule.InvokeVoidAsync("deactivate", _instanceId);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task HandleValidSubmitAsync()
    {
        if (IsSaving)
        {
            return;
        }

        await OnSave.InvokeAsync(Input);
    }

    private async Task CloseAsync()
    {
        if (IsSaving)
        {
            return;
        }

        await OnClose.InvokeAsync();
    }

    private async Task HandleBackdropClickAsync()
    {
        await CloseAsync();
    }

    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            await CloseAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        var module = Interlocked.Exchange(ref _focusModule, null);
        if (module is null)
        {
            return;
        }

        try
        {
            await module.InvokeVoidAsync("deactivate", _instanceId);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }

        try
        {
            await module.DisposeAsync();
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }
}
