namespace DashStack.Blazor.Features.Inbox.Models;

public enum MailFolder
{
    Inbox,
    Starred,
    Sent,
    Draft,
    Spam,
    Important,
    Bin,
}

public enum MailLabel
{
    Primary,
    Social,
    Work,
    Friends,
}

public sealed record MailFolderItem(
    MailFolder Folder,
    string Name,
    string IconClass,
    int Count);

public sealed record MailLabelItem(
    MailLabel Label,
    string Name,
    string CssClass);

public sealed record MailReply(
    string Id,
    string AuthorName,
    string AuthorEmail,
    string Body,
    string Timestamp);

public sealed record MailMessage(
    string Id,
    string SenderName,
    string SenderEmail,
    string RecipientEmail,
    string Subject,
    string Preview,
    string Body,
    string Timestamp,
    bool IsRead,
    bool IsStarred,
    bool IsArchived,
    MailFolder Folder,
    MailLabel Label,
    IReadOnlyList<MailReply> Replies);

public sealed record ComposeMailRequest(
    string To,
    string Subject,
    string Body,
    MailLabel Label);

public sealed record MailQueryResult(
    IReadOnlyList<MailMessage> Items,
    int TotalCount,
    int Page,
    int PageSize);
