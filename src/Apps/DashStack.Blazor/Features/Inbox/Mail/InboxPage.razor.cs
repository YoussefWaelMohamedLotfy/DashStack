using DashStack.Blazor.Features.Inbox.Models;
using DashStack.Blazor.Features.Inbox.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Inbox.Mail;

public partial class InboxPage : IDisposable
{
    private const int PageSize = 12;

    private CancellationTokenSource? _loadCts;
    private readonly HashSet<string> _selectedIds = new(StringComparer.Ordinal);

    [Inject]
    private IInboxService InboxService { get; set; } = default!;

    private IReadOnlyList<MailFolderItem> Folders { get; set; } = [];
    private IReadOnlyList<MailLabelItem> Labels { get; set; } = [];
    private IReadOnlyList<MailMessage> Messages { get; set; } = [];
    private IReadOnlyCollection<string> SelectedIds => _selectedIds;
    private MailFolder SelectedFolder { get; set; } = MailFolder.Inbox;
    private MailLabel? SelectedLabel { get; set; }
    private string SearchQuery { get; set; } = string.Empty;
    private int CurrentPage { get; set; } = 1;
    private int TotalCount { get; set; }
    private bool IsLoading { get; set; } = true;
    private bool IsComposeOpen { get; set; }
    private MailMessage? SelectedMessage { get; set; }
    private string? StatusNotice { get; set; }

    private int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    private bool AreAllVisibleSelected =>
        Messages.Count > 0 && Messages.All(m => _selectedIds.Contains(m.Id));

    private string PaginationSummary
    {
        get
        {
            if (TotalCount == 0)
            {
                return "Showing 0 of 0";
            }

            var start = ((CurrentPage - 1) * PageSize) + 1;
            var end = Math.Min(TotalCount, CurrentPage * PageSize);
            return $"Showing {start}-{end} of {TotalCount:N0}";
        }
    }

    protected override async Task OnInitializedAsync()
    {
        Labels = InboxService.GetLabels();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        IsLoading = true;
        try
        {
            Folders = InboxService.GetFolders();
            var result = await InboxService.GetMessagesAsync(
                SelectedFolder,
                SelectedLabel,
                SearchQuery,
                CurrentPage,
                PageSize,
                token);

            if (!token.IsCancellationRequested)
            {
                Messages = result.Items;
                TotalCount = result.TotalCount;
                CurrentPage = result.Page;
                _selectedIds.IntersectWith(Messages.Select(m => m.Id));
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer filter/search/navigation request or disposal.
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                IsLoading = false;
            }
        }
    }

    private async Task SelectFolderAsync(MailFolder folder)
    {
        SelectedFolder = folder;
        SelectedMessage = null;
        CurrentPage = 1;
        _selectedIds.Clear();
        await RefreshAsync();
    }

    private async Task SelectLabelAsync(MailLabel? label)
    {
        SelectedLabel = label;
        SelectedMessage = null;
        CurrentPage = 1;
        _selectedIds.Clear();
        await RefreshAsync();
    }

    private async Task OnSearchInputAsync(ChangeEventArgs e)
    {
        SearchQuery = e.Value?.ToString() ?? string.Empty;
        CurrentPage = 1;
        SelectedMessage = null;
        _selectedIds.Clear();
        await RefreshAsync();
    }

    private async Task PreviousPageAsync()
    {
        if (CurrentPage <= 1)
        {
            return;
        }

        CurrentPage--;
        _selectedIds.Clear();
        await RefreshAsync();
    }

    private async Task NextPageAsync()
    {
        if (CurrentPage >= TotalPages)
        {
            return;
        }

        CurrentPage++;
        _selectedIds.Clear();
        await RefreshAsync();
    }

    private void ToggleSelectAll(ChangeEventArgs e)
    {
        if (e.Value is true)
        {
            foreach (var message in Messages)
            {
                _selectedIds.Add(message.Id);
            }
        }
        else
        {
            _selectedIds.Clear();
        }
    }

    private void ToggleMessageSelection(string id, bool isSelected)
    {
        if (isSelected)
        {
            _selectedIds.Add(id);
        }
        else
        {
            _selectedIds.Remove(id);
        }
    }

    private async Task OpenMessageAsync(string id)
    {
        var updated = await InboxService.MarkAsReadAsync(id, CancellationToken.None);
        SelectedMessage = updated ?? await InboxService.GetMessageByIdAsync(id, CancellationToken.None);
        await RefreshAsync();
    }

    private void CloseDetail() => SelectedMessage = null;

    private async Task ToggleStarAsync(string id)
    {
        var updated = await InboxService.ToggleStarAsync(id, CancellationToken.None);
        if (SelectedMessage is not null && string.Equals(SelectedMessage.Id, id, StringComparison.Ordinal))
        {
            SelectedMessage = updated;
        }

        await RefreshAsync();
    }

    private async Task ArchiveSelectedAsync()
    {
        if (_selectedIds.Count == 0)
        {
            return;
        }

        var count = await InboxService.ArchiveMessagesAsync([.. _selectedIds], CancellationToken.None);
        _selectedIds.Clear();
        StatusNotice = count == 1 ? "1 message archived." : $"{count} messages archived.";
        await RefreshAsync();
    }

    private async Task MarkSelectedReadAsync()
    {
        if (_selectedIds.Count == 0)
        {
            return;
        }

        foreach (var id in _selectedIds.ToArray())
        {
            await InboxService.MarkAsReadAsync(id, CancellationToken.None);
        }

        var count = _selectedIds.Count;
        _selectedIds.Clear();
        StatusNotice = count == 1 ? "1 message marked as read." : $"{count} messages marked as read.";
        await RefreshAsync();
    }

    private async Task DeleteSelectedAsync()
    {
        if (_selectedIds.Count == 0)
        {
            return;
        }

        var count = await InboxService.DeleteMessagesAsync([.. _selectedIds], CancellationToken.None);
        _selectedIds.Clear();
        StatusNotice = SelectedFolder == MailFolder.Bin
            ? $"{count} message(s) permanently deleted."
            : $"{count} message(s) moved to Bin.";
        await RefreshAsync();
    }

    private async Task ArchiveSingleAsync(string id)
    {
        await InboxService.ArchiveMessagesAsync([id], CancellationToken.None);
        SelectedMessage = null;
        StatusNotice = "Message archived.";
        await RefreshAsync();
    }

    private async Task DeleteSingleAsync(string id)
    {
        await InboxService.DeleteMessagesAsync([id], CancellationToken.None);
        SelectedMessage = null;
        StatusNotice = SelectedFolder == MailFolder.Bin
            ? "Message permanently deleted."
            : "Message moved to Bin.";
        await RefreshAsync();
    }

    private async Task SendReplyAsync(string body)
    {
        if (SelectedMessage is null)
        {
            return;
        }

        var updated = await InboxService.AddReplyAsync(SelectedMessage.Id, body, CancellationToken.None);
        if (updated is not null)
        {
            SelectedMessage = updated;
            StatusNotice = "Reply sent.";
        }
    }

    private void OpenCompose() => IsComposeOpen = true;

    private void CloseCompose() => IsComposeOpen = false;

    private async Task SendComposedMessageAsync(ComposeMailRequest request)
    {
        await InboxService.SendMessageAsync(request, CancellationToken.None);
        IsComposeOpen = false;
        StatusNotice = $"Message sent to {request.To}.";
        await RefreshAsync();
    }

    private void DismissNotice() => StatusNotice = null;

    private static string GetLabelCssClass(MailLabel label) => label switch
    {
        MailLabel.Primary => "ds-badge-primary",
        MailLabel.Social => "ds-badge-social",
        MailLabel.Work => "ds-badge-work",
        MailLabel.Friends => "ds-badge-friends",
        _ => "ds-badge-primary",
    };

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        var cts = Interlocked.Exchange(ref _loadCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
