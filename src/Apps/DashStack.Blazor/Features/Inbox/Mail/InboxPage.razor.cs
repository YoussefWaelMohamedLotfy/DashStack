using DashStack.Blazor.Features.Inbox.Models;
using DashStack.Blazor.Features.Inbox.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Inbox.Mail;

public partial class InboxPage : IDisposable
{
    private const int PageSize = 12;

    private readonly CancellationTokenSource _disposeCts = new();
    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _openCts;
    private int _viewVersion;
    private bool _disposed;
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
        if (_disposed)
        {
            return;
        }

        var cts = CancellationTokenSource.CreateLinkedTokenSource(_disposeCts.Token);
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
        await InvalidateViewAsync();
        SelectedFolder = folder;
        SelectedMessage = null;
        CurrentPage = 1;
        _selectedIds.Clear();
        await RefreshAsync();
    }

    private async Task SelectLabelAsync(MailLabel? label)
    {
        await InvalidateViewAsync();
        SelectedLabel = label;
        SelectedMessage = null;
        CurrentPage = 1;
        _selectedIds.Clear();
        await RefreshAsync();
    }

    private async Task OnSearchInputAsync(ChangeEventArgs e)
    {
        await InvalidateViewAsync();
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

        await InvalidateViewAsync();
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

        await InvalidateViewAsync();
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
        if (_disposed)
        {
            return;
        }

        var viewVersion = Interlocked.Increment(ref _viewVersion);
        var cts = CancellationTokenSource.CreateLinkedTokenSource(_disposeCts.Token);
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _openCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var updated = await InboxService.MarkAsReadAsync(id, token);
            if (!IsCurrentView(viewVersion, token))
            {
                return;
            }

            var message = updated ?? await InboxService.GetMessageByIdAsync(id, token);
            if (!IsCurrentView(viewVersion, token))
            {
                return;
            }

            SelectedMessage = message;
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by another open/navigation request or component disposal.
        }
    }

    private void CloseDetail()
    {
        Interlocked.Increment(ref _viewVersion);
        var previousCts = Interlocked.Exchange(ref _openCts, null);
        if (previousCts is not null)
        {
            previousCts.Cancel();
            previousCts.Dispose();
        }

        SelectedMessage = null;
    }

    private async Task ToggleStarAsync(string id)
    {
        if (_disposed)
        {
            return;
        }

        var viewVersion = Volatile.Read(ref _viewVersion);
        var token = _disposeCts.Token;
        try
        {
            var updated = await InboxService.ToggleStarAsync(id, token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            if (IsCurrentView(viewVersion, token)
                && SelectedMessage is not null
                && string.Equals(SelectedMessage.Id, id, StringComparison.Ordinal))
            {
                SelectedMessage = updated;
            }

            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while toggling star.
        }
    }

    private async Task ArchiveSelectedAsync()
    {
        if (_disposed || _selectedIds.Count == 0)
        {
            return;
        }

        var targetIds = _selectedIds.ToArray();
        var token = _disposeCts.Token;
        try
        {
            var count = await InboxService.ArchiveMessagesAsync(targetIds, token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            _selectedIds.ExceptWith(targetIds);
            StatusNotice = count == 1 ? "1 message archived." : $"{count} messages archived.";
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while archiving selected messages.
        }
    }

    private async Task MarkSelectedReadAsync()
    {
        if (_disposed || _selectedIds.Count == 0)
        {
            return;
        }

        var targetIds = _selectedIds.ToArray();
        var token = _disposeCts.Token;
        try
        {
            var count = await InboxService.MarkAsReadAsync(targetIds, token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            _selectedIds.ExceptWith(targetIds);
            StatusNotice = count == 1 ? "1 message marked as read." : $"{count} messages marked as read.";
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while marking selected messages as read.
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (_disposed || _selectedIds.Count == 0)
        {
            return;
        }

        var targetIds = _selectedIds.ToArray();
        var folder = SelectedFolder;
        var token = _disposeCts.Token;
        try
        {
            var count = await InboxService.DeleteMessagesAsync(targetIds, token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            _selectedIds.ExceptWith(targetIds);
            StatusNotice = folder == MailFolder.Bin
                ? $"{count} message(s) permanently deleted."
                : $"{count} message(s) moved to Bin.";
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while deleting selected messages.
        }
    }

    private async Task ArchiveSingleAsync(string id)
    {
        if (_disposed)
        {
            return;
        }

        var viewVersion = Volatile.Read(ref _viewVersion);
        var token = _disposeCts.Token;
        try
        {
            await InboxService.ArchiveMessagesAsync([id], token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            if (IsCurrentView(viewVersion, token)
                && SelectedMessage is not null
                && string.Equals(SelectedMessage.Id, id, StringComparison.Ordinal))
            {
                SelectedMessage = null;
            }

            StatusNotice = "Message archived.";
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while archiving message.
        }
    }

    private async Task DeleteSingleAsync(string id)
    {
        if (_disposed)
        {
            return;
        }

        var viewVersion = Volatile.Read(ref _viewVersion);
        var folder = SelectedFolder;
        var token = _disposeCts.Token;
        try
        {
            await InboxService.DeleteMessagesAsync([id], token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            if (IsCurrentView(viewVersion, token)
                && SelectedMessage is not null
                && string.Equals(SelectedMessage.Id, id, StringComparison.Ordinal))
            {
                SelectedMessage = null;
            }

            StatusNotice = folder == MailFolder.Bin
                ? "Message permanently deleted."
                : "Message moved to Bin.";
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while deleting message.
        }
    }

    private async Task SendReplyAsync(string body)
    {
        if (_disposed || SelectedMessage is null)
        {
            return;
        }

        var messageId = SelectedMessage.Id;
        var viewVersion = Volatile.Read(ref _viewVersion);
        var token = _disposeCts.Token;
        try
        {
            var updated = await InboxService.AddReplyAsync(messageId, body, token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            if (updated is not null)
            {
                if (IsCurrentView(viewVersion, token)
                    && SelectedMessage is not null
                    && string.Equals(SelectedMessage.Id, messageId, StringComparison.Ordinal))
                {
                    SelectedMessage = updated;
                }

                StatusNotice = "Reply sent.";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while sending reply.
        }
    }

    private void OpenCompose() => IsComposeOpen = true;

    private void CloseCompose() => IsComposeOpen = false;

    private async Task SendComposedMessageAsync(ComposeMailRequest request)
    {
        if (_disposed)
        {
            return;
        }

        var token = _disposeCts.Token;
        try
        {
            await InboxService.SendMessageAsync(request, token);
            if (_disposed || token.IsCancellationRequested)
            {
                return;
            }

            IsComposeOpen = false;
            StatusNotice = $"Message sent to {request.To}.";
            await RefreshAsync();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Component was disposed while sending message.
        }
    }

    private void DismissNotice() => StatusNotice = null;

    private bool IsCurrentView(int viewVersion, CancellationToken token) =>
        !_disposed && !token.IsCancellationRequested && viewVersion == Volatile.Read(ref _viewVersion);

    private async Task InvalidateViewAsync()
    {
        Interlocked.Increment(ref _viewVersion);
        var previousCts = Interlocked.Exchange(ref _openCts, null);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }
    }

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
        if (!disposing || _disposed)
        {
            return;
        }

        _disposed = true;
        _disposeCts.Cancel();

        var openCts = Interlocked.Exchange(ref _openCts, null);
        if (openCts is not null)
        {
            openCts.Cancel();
            openCts.Dispose();
        }

        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        if (loadCts is not null)
        {
            loadCts.Cancel();
            loadCts.Dispose();
        }

        _disposeCts.Dispose();
    }
}
