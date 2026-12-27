using DashStack.Blazor.Features.Inbox.Models;

namespace DashStack.Blazor.Features.Inbox.Services;

public interface IInboxService
{
    IReadOnlyList<MailFolderItem> GetFolders();

    IReadOnlyList<MailLabelItem> GetLabels();

    Task<MailQueryResult> GetMessagesAsync(
        MailFolder folder,
        MailLabel? labelFilter = null,
        string? searchQuery = null,
        int page = 1,
        int pageSize = 12,
        CancellationToken cancellationToken = default);

    Task<MailMessage?> GetMessageByIdAsync(string id, CancellationToken cancellationToken = default);

    Task<MailMessage?> ToggleStarAsync(string id, CancellationToken cancellationToken = default);

    Task<MailMessage?> MarkAsReadAsync(string id, CancellationToken cancellationToken = default);

    Task<int> MarkAsReadAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default);

    Task<int> ArchiveMessagesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default);

    Task<int> DeleteMessagesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default);

    Task<MailMessage?> AddReplyAsync(string messageId, string body, CancellationToken cancellationToken = default);

    Task<MailMessage> SendMessageAsync(ComposeMailRequest request, CancellationToken cancellationToken = default);
}
