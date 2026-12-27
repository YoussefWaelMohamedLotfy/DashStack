using DashStack.Blazor.Features.Inbox.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Inbox.Mail;

public partial class ComposeMailModal
{
    private string _to = string.Empty;
    private string _subject = string.Empty;
    private string _body = string.Empty;
    private MailLabel _label = MailLabel.Primary;
    private string? _validationError;

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public EventCallback<ComposeMailRequest> OnSend { get; set; }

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
        ResetFields();
        await OnSend.InvokeAsync(request);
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
}
