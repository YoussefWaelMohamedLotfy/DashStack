using DashStack.Blazor.Features.Contact.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DashStack.Blazor.Features.Contact.Overview;

public partial class AddContactModal
{
    private bool _wasOpen;

    [Parameter]
    public bool IsOpen { get; set; }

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
        }

        _wasOpen = IsOpen;
    }

    private async Task HandleValidSubmitAsync()
    {
        await OnSave.InvokeAsync(Input);
    }

    private async Task CloseAsync()
    {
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
}
