using DashStack.Blazor.Features.Inbox.Models;
using DashStack.Blazor.Features.Inbox.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockInboxServiceTests
{
    [Test]
    public async Task GetFoldersReturnsExpectedFoldersInOrder()
    {
        MockInboxService service = new();

        var folders = service.GetFolders();

        await Assert.That(folders.Select(f => f.Name).ToList()).IsEquivalentTo(
            ["Inbox", "Starred", "Sent", "Draft", "Spam", "Important", "Bin"],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetLabelsReturnsExpectedLabelsInOrder()
    {
        MockInboxService service = new();

        var labels = service.GetLabels();

        await Assert.That(labels.Select(l => l.Name).ToList()).IsEquivalentTo(
            ["Primary", "Social", "Work", "Friends"],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetMessagesAsyncSupportsPaginationAndFiltering()
    {
        MockInboxService service = new();

        var page1 = await service.GetMessagesAsync(MailFolder.Inbox, page: 1, pageSize: 12);
        var page2 = await service.GetMessagesAsync(MailFolder.Inbox, page: 2, pageSize: 12);
        var workOnly = await service.GetMessagesAsync(MailFolder.Inbox, labelFilter: MailLabel.Work);

        await Assert.That(page1.Items.Count).IsEqualTo(12);
        await Assert.That(page1.TotalCount).IsEqualTo(14);
        await Assert.That(page2.Items.Count).IsEqualTo(2);
        await Assert.That(workOnly.Items.All(m => m.Label == MailLabel.Work)).IsTrue();
    }

    [Test]
    public async Task GetMessagesAsyncMatchesSearchQueryCaseInsensitively()
    {
        MockInboxService service = new();

        var result = await service.GetMessagesAsync(MailFolder.Inbox, searchQuery: "acbsp");

        await Assert.That(result.TotalCount).IsEqualTo(1);
        await Assert.That(result.Items[0].SenderName).IsEqualTo("Jullu Jalal");
    }

    [Test]
    public async Task ToggleStarAndArchiveAndDeleteUpdateState()
    {
        MockInboxService service = new();

        var starred = await service.ToggleStarAsync("m-01");
        await Assert.That(starred).IsNotNull();
        await Assert.That(starred!.IsStarred).IsTrue();

        var archivedCount = await service.ArchiveMessagesAsync(["m-02"]);
        await Assert.That(archivedCount).IsEqualTo(1);

        var deletedCount = await service.DeleteMessagesAsync(["m-03"]);
        await Assert.That(deletedCount).IsEqualTo(1);

        var binResult = await service.GetMessagesAsync(MailFolder.Bin);
        await Assert.That(binResult.Items.Any(m => m.Id == "m-03")).IsTrue();
    }

    [Test]
    public async Task SendMessageAndAddReplyPersistInMemory()
    {
        MockInboxService service = new();

        var sent = await service.SendMessageAsync(new ComposeMailRequest(
            "team@dashstack.io",
            "Sprint Kickoff",
            "Please review the sprint goals before standup.",
            MailLabel.Work));

        await Assert.That(sent.Folder).IsEqualTo(MailFolder.Sent);
        await Assert.That(sent.Subject).IsEqualTo("Sprint Kickoff");

        var replied = await service.AddReplyAsync(sent.Id, "Added notes to the board.");
        await Assert.That(replied).IsNotNull();
        await Assert.That(replied!.Replies.Count).IsEqualTo(1);
        await Assert.That(replied.Replies[0].Body).IsEqualTo("Added notes to the board.");
    }

    [Test]
    public async Task GetMessagesAsyncHonorsCancelledToken()
    {
        MockInboxService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetMessagesAsync(MailFolder.Inbox, cancellationToken: cts.Token))
            .Throws<OperationCanceledException>();
    }

    [Test]
    public async Task MarkAsReadAsyncBulkMarksOnlyUnreadMessagesAndHonorsCancelledToken()
    {
        MockInboxService service = new();

        // m-01 and m-02 are unread; m-03 is already read; missing ID is ignored.
        var markedCount = await service.MarkAsReadAsync(["m-01", "m-02", "m-03", "missing"]);
        await Assert.That(markedCount).IsEqualTo(2);

        var secondPass = await service.MarkAsReadAsync(["m-01", "m-02"]);
        await Assert.That(secondPass).IsEqualTo(0);

        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.MarkAsReadAsync(["m-04"], cts.Token))
            .Throws<OperationCanceledException>();
    }
}
