using Bunit;

using DashStack.Blazor.Features.Inbox.Mail;
using DashStack.Blazor.Features.Inbox.Models;
using DashStack.Blazor.Features.Inbox.Services;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class InboxPageTests
{
    [Test]
    public async Task RendersSidebarMessageListAndPaginationOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Inbox");
        await Assert.That(cut.FindAll(".ds-inbox-folder-btn").Count).IsEqualTo(7);
        await Assert.That(cut.FindAll(".ds-inbox-label-btn").Count).IsEqualTo(4);
        await Assert.That(cut.FindAll(".ds-inbox-row").Count).IsEqualTo(12);
        await Assert.That(cut.Find(".ds-inbox-pagination-text").TextContent).IsEqualTo("Showing 1-12 of 14");
    }

    [Test]
    public async Task RendersLiteralAriaPressedTokensOnStarAndLabelButtons()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        var firstStar = cut.Find(".ds-inbox-star-btn");
        await Assert.That(firstStar.GetAttribute("aria-pressed")).IsEqualTo("false");

        await firstStar.ClickAsync();
        await Assert.That(cut.Find(".ds-inbox-star-btn").GetAttribute("aria-pressed")).IsEqualTo("true");

        var firstLabel = cut.Find(".ds-inbox-label-btn");
        await Assert.That(firstLabel.GetAttribute("aria-pressed")).IsEqualTo("false");

        await firstLabel.ClickAsync();
        await Assert.That(cut.Find(".ds-inbox-label-btn").GetAttribute("aria-pressed")).IsEqualTo("true");
    }

    [Test]
    public async Task FiltersMessagesBySearchAndLabel()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        await cut.Find("input[aria-label='Search mail']").InputAsync(new() { Value = "Minerva" });
        await Assert.That(cut.FindAll(".ds-inbox-row").Count).IsEqualTo(1);
        await Assert.That(cut.Markup).Contains("Minerva Barnett");

        await cut.Find("input[aria-label='Search mail']").InputAsync(new() { Value = string.Empty });
        await cut.FindAll(".ds-inbox-label-btn")[2].ClickAsync();
        await Assert.That(cut.FindAll(".ds-inbox-row").Count).IsGreaterThan(0);
        await Assert.That(cut.Markup).DoesNotContain("Sophia Turner");
    }

    [Test]
    public async Task OpensMessageDetailAddsReplyAndNavigatesBack()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        await cut.Find(".ds-inbox-row-open").ClickAsync();
        await Assert.That(cut.Find(".ds-inbox-detail-subject").TextContent)
            .IsEqualTo("Our Bachelor of Commerce program is ACBSP-accredited");

        var starBtn = cut.Find("button[aria-label='Star message']");
        await Assert.That(starBtn.GetAttribute("aria-pressed")).IsEqualTo("false");

        var replyBox = cut.Find("#inbox-quick-reply");
        await Assert.That(replyBox.GetAttribute("aria-label")).IsNull();
        await replyBox.InputAsync(new() { Value = "Looks great, approved!" });
        await cut.Find("form.ds-inbox-reply-box").SubmitAsync();
        await Assert.That(cut.Markup).Contains("Looks great, approved!");

        await cut.Find("button[aria-label='Back to message list']").ClickAsync();
        await Assert.That(cut.FindAll(".ds-inbox-row").Count).IsEqualTo(12);
    }

    [Test]
    public async Task PaginationAdvancesToNextPage()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        await cut.Find("button[aria-label='Next page']").ClickAsync();
        await Assert.That(cut.FindAll(".ds-inbox-row").Count).IsEqualTo(2);
        await Assert.That(cut.Find(".ds-inbox-pagination-text").TextContent).IsEqualTo("Showing 13-14 of 14");
    }

    [Test]
    public async Task ComposeModalRendersInsideInboxPageRootSendsMessageAndCloses()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        await cut.Find(".ds-inbox-compose-btn").ClickAsync();
        await Assert.That(cut.Find(".ds-inbox-page .ds-inbox-modal-backdrop [role='dialog']")).IsNotNull();
        await Assert.That(cut.Find("#compose-label").GetAttribute("aria-label")).IsNull();

        await cut.Find("#compose-to").InputAsync(new() { Value = "alex@dashstack.io" });
        await cut.Find("#compose-subject").InputAsync(new() { Value = "Weekly Sync" });
        await cut.Find("#compose-body").InputAsync(new() { Value = "See you at 10 AM tomorrow." });
        await cut.Find("form.ds-inbox-modal-body").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Message sent to alex@dashstack.io.");
    }

    [Test]
    public async Task ComposeModalClosesOnEscapeAndPreservesDraftWhenSendFails()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;

        var closedCount = 0;
        var cut = context.Render<ComposeMailModal>(parameters => parameters
            .Add(p => p.IsOpen, true)
            .Add(p => p.OnClose, () => closedCount++)
            .Add(p => p.OnSend, _ => throw new InvalidOperationException("Send failed")));

        await cut.Find("#compose-to").InputAsync(new() { Value = "draft@dashstack.io" });
        await cut.Find("#compose-subject").InputAsync(new() { Value = "Draft Subject" });
        await cut.Find("#compose-body").InputAsync(new() { Value = "Keep this message body." });

        await Assert.That(() => cut.Find("form.ds-inbox-modal-body").SubmitAsync())
            .Throws<InvalidOperationException>();

        await Assert.That(cut.Find("#compose-to").GetAttribute("value")).IsEqualTo("draft@dashstack.io");
        await Assert.That(cut.Find("#compose-subject").GetAttribute("value")).IsEqualTo("Draft Subject");
        await Assert.That(cut.Find("#compose-body").GetAttribute("value")).IsEqualTo("Keep this message body.");

        await cut.Find("[role='dialog']").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
        await Assert.That(closedCount).IsEqualTo(1);
    }

    [Test]
    public async Task MessageDetailPreservesReplyWhenSendFails()
    {
        await using BunitContext context = new();
        var message = new MailMessage(
            "m-test",
            "Ada Lovelace",
            "ada@dashstack.io",
            "admin@dashstack.io",
            "Test Subject",
            "Preview",
            "Body",
            "9:00 AM",
            IsRead: true,
            IsStarred: false,
            IsArchived: false,
            MailFolder.Inbox,
            MailLabel.Work,
            []);

        var cut = context.Render<InboxMessageDetail>(parameters => parameters
            .Add(p => p.Message, message)
            .Add(p => p.OnSendReply, _ => throw new InvalidOperationException("Reply failed")));

        await cut.Find("#inbox-quick-reply").InputAsync(new() { Value = "Preserve this reply." });

        await Assert.That(() => cut.Find("form.ds-inbox-reply-box").SubmitAsync())
            .Throws<InvalidOperationException>();

        await Assert.That(cut.Find("#inbox-quick-reply").GetAttribute("value")).IsEqualTo("Preserve this reply.");
    }

    [Test]
    public async Task SelectingMessageEnablesToolbarActionsAndDeletesMessage()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        await cut.Find(".ds-inbox-row input[type='checkbox']").ChangeAsync(new() { Value = true });
        await cut.Find("button[aria-label='Delete selected messages']").ClickAsync();

        await Assert.That(cut.Find(".ds-inbox-pagination-text").TextContent).IsEqualTo("Showing 1-12 of 13");
    }

    [Test]
    public async Task MarkSelectedReadReportsCountOfNewlyReadMessages()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        // m-01 is unread; m-03 is already read. Re-query after each render for fresh event handler IDs.
        await cut.FindAll(".ds-inbox-row input[type='checkbox']")[0].ChangeAsync(new() { Value = true });
        await cut.FindAll(".ds-inbox-row input[type='checkbox']")[2].ChangeAsync(new() { Value = true });
        await cut.Find("button[aria-label='Mark selected messages as read']").ClickAsync();

        await Assert.That(cut.Find(".ds-inbox-notice").TextContent).Contains("1 message marked as read.");
    }

    [Test]
    public async Task LateOpenMessageResponseDoesNotReopenDetailAfterBack()
    {
        await using BunitContext context = new();
        DelayedMarkAsReadInboxService service = new();
        context.Services.AddSingleton<IInboxService>(service);

        var cut = context.Render<InboxPage>();

        var openTask = cut.Find(".ds-inbox-row-open").ClickAsync();
        await service.MarkAsReadStarted.Task;

        // Close detail / invalidate view before the pending MarkAsReadAsync completes.
        await cut.Find("input[aria-label='Search mail']").InputAsync(new() { Value = "Jullu" });
        await Assert.That(service.ObservedCancellationToken.IsCancellationRequested).IsTrue();

        service.CompleteMarkAsRead();
        await openTask;

        await Assert.That(cut.FindAll(".ds-inbox-detail").Count).IsEqualTo(0);
    }

    private sealed class DelayedMarkAsReadInboxService : IInboxService
    {
        private readonly MockInboxService _inner = new();
        private readonly TaskCompletionSource<MailMessage?> _markAsReadTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource MarkAsReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CancellationToken ObservedCancellationToken { get; private set; }

        public IReadOnlyList<MailFolderItem> GetFolders() => _inner.GetFolders();

        public IReadOnlyList<MailLabelItem> GetLabels() => _inner.GetLabels();

        public Task<MailQueryResult> GetMessagesAsync(
            MailFolder folder,
            MailLabel? labelFilter = null,
            string? searchQuery = null,
            int page = 1,
            int pageSize = 12,
            CancellationToken cancellationToken = default) =>
            _inner.GetMessagesAsync(folder, labelFilter, searchQuery, page, pageSize, cancellationToken);

        public Task<MailMessage?> GetMessageByIdAsync(string id, CancellationToken cancellationToken = default) =>
            _inner.GetMessageByIdAsync(id, cancellationToken);

        public Task<MailMessage?> ToggleStarAsync(string id, CancellationToken cancellationToken = default) =>
            _inner.ToggleStarAsync(id, cancellationToken);

        public Task<MailMessage?> MarkAsReadAsync(string id, CancellationToken cancellationToken = default)
        {
            ObservedCancellationToken = cancellationToken;
            MarkAsReadStarted.TrySetResult();
            return _markAsReadTcs.Task;
        }

        public Task<int> MarkAsReadAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default) =>
            _inner.MarkAsReadAsync(ids, cancellationToken);

        public Task<int> ArchiveMessagesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default) =>
            _inner.ArchiveMessagesAsync(ids, cancellationToken);

        public Task<int> DeleteMessagesAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken = default) =>
            _inner.DeleteMessagesAsync(ids, cancellationToken);

        public Task<MailMessage?> AddReplyAsync(string messageId, string body, CancellationToken cancellationToken = default) =>
            _inner.AddReplyAsync(messageId, body, cancellationToken);

        public Task<MailMessage> SendMessageAsync(ComposeMailRequest request, CancellationToken cancellationToken = default) =>
            _inner.SendMessageAsync(request, cancellationToken);

        public void CompleteMarkAsRead()
        {
            var message = _inner.GetMessageByIdAsync("m-01", CancellationToken.None).GetAwaiter().GetResult();
            _markAsReadTcs.TrySetResult(message);
        }
    }
}
