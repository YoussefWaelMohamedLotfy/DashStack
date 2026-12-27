using DashStack.Blazor.Features.Inbox.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Inbox.Mail;

public partial class InboxSidebar
{
    [Parameter, EditorRequired]
    public IReadOnlyList<MailFolderItem> Folders { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<MailLabelItem> Labels { get; set; } = [];

    [Parameter]
    public MailFolder SelectedFolder { get; set; }

    [Parameter]
    public MailLabel? SelectedLabel { get; set; }

    [Parameter]
    public EventCallback<MailFolder> OnFolderSelected { get; set; }

    [Parameter]
    public EventCallback<MailLabel?> OnLabelSelected { get; set; }

    [Parameter]
    public EventCallback OnComposeClicked { get; set; }

    private Task ToggleLabelAsync(MailLabel label)
    {
        MailLabel? next = SelectedLabel == label ? null : label;
        return OnLabelSelected.InvokeAsync(next);
    }
}
