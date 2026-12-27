using DashStack.Blazor.Features.Inbox.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Inbox.Mail;

public partial class InboxMessageDetail
{
    private string _replyText = string.Empty;

    [Parameter, EditorRequired]
    public MailMessage Message { get; set; } = default!;

    [Parameter]
    public EventCallback OnBack { get; set; }

    [Parameter]
    public EventCallback<string> OnToggleStar { get; set; }

    [Parameter]
    public EventCallback<string> OnArchive { get; set; }

    [Parameter]
    public EventCallback<string> OnDelete { get; set; }

    [Parameter]
    public EventCallback<string> OnSendReply { get; set; }

    private async Task SubmitReplyAsync()
    {
        if (string.IsNullOrWhiteSpace(_replyText))
        {
            return;
        }

        var body = _replyText.Trim();
        _replyText = string.Empty;
        await OnSendReply.InvokeAsync(body);
    }

    private static string GetLabelCssClass(MailLabel label) => label switch
    {
        MailLabel.Primary => "ds-badge-primary",
        MailLabel.Social => "ds-badge-social",
        MailLabel.Work => "ds-badge-work",
        MailLabel.Friends => "ds-badge-friends",
        _ => "ds-badge-primary",
    };

    private static string GetInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
        {
            return parts[0][..1].ToUpperInvariant();
        }

        return string.Concat(parts[0][..1], parts[^1][..1]).ToUpperInvariant();
    }

    private static string[] GetParagraphs(string body) =>
        body.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
}
