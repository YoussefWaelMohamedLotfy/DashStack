using DashStack.Blazor.Features.Inbox.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.Inbox.Mail;

public partial class ComposeMailModal : IAsyncDisposable
{
    private const string JsModulePath = "./Features/Inbox/Mail/ComposeMailModal.razor.js";

    private string _to = string.Empty;
    private string _subject = string.Empty;
    private string _body = string.Empty;
    private MailLabel _label = MailLabel.Primary;
    private string? _validationError;

    private ElementReference _dialogRef;
    private ElementReference _toInputRef;
    private IJSObjectReference? _jsModule;
    private bool _wasOpen;
    private bool _disposed;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public EventCallback<ComposeMailRequest> OnSend { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (IsOpen && !_wasOpen)
        {
            _wasOpen = true;
            await ActivateFocusTrapAsync();
        }
        else if (!IsOpen && _wasOpen)
        {
            _wasOpen = false;
            await DeactivateFocusTrapAsync();
        }
    }

    private async Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            await CloseAsync();
        }
    }

    private async Task SubmitAsync()
    {
        if (string.IsNullOrWhiteSpace(_to))
        {
            _validationError = "Please enter a recipient email address.";
            return;
        }

        if (string.IsNullOrWhiteSpace(_body))
        {
            _validationError = "Please write a message before sending.";
            return;
        }

        _validationError = null;
        var request = new ComposeMailRequest(_to.Trim(), _subject.Trim(), _body.Trim(), _label);
        await OnSend.InvokeAsync(request);
        ResetFields();
    }

    private Task CloseAsync()
    {
        _validationError = null;
        ResetFields();
        return OnClose.InvokeAsync();
    }

    private void ResetFields()
    {
        _to = string.Empty;
        _subject = string.Empty;
        _body = string.Empty;
        _label = MailLabel.Primary;
    }

    private async Task ActivateFocusTrapAsync()
    {
        try
        {
            _jsModule ??= await JsRuntime.InvokeAsync<IJSObjectReference>("import", JsModulePath);
            if (_disposed || !IsOpen)
            {
                return;
            }

            await _jsModule.InvokeVoidAsync("activate", _dialogRef, _toInputRef);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task DeactivateFocusTrapAsync()
    {
        if (_jsModule is null)
        {
            return;
        }

        try
        {
            await _jsModule.InvokeVoidAsync("deactivate");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_wasOpen)
        {
            _wasOpen = false;
            await DeactivateFocusTrapAsync();
        }

        if (_jsModule is not null)
        {
            try
            {
                await _jsModule.DisposeAsync();
            }
            catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
            {
                // Ignore interop failures during circuit teardown.
            }
        }

        GC.SuppressFinalize(this);
    }
}
