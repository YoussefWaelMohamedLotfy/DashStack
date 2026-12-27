using Bunit;

using DashStack.Blazor.Features.Inbox.Mail;
using DashStack.Blazor.Features.Inbox.Services;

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

        await cut.Find("textarea[aria-label='Reply message']").InputAsync(new() { Value = "Looks great, approved!" });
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
    public async Task ComposeModalSendsMessageAndCloses()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInboxService, MockInboxService>();

        var cut = context.Render<InboxPage>();

        await cut.Find(".ds-inbox-compose-btn").ClickAsync();
        await Assert.That(cut.Find("[role='dialog']")).IsNotNull();

        await cut.Find("#compose-to").InputAsync(new() { Value = "alex@dashstack.io" });
        await cut.Find("#compose-subject").InputAsync(new() { Value = "Weekly Sync" });
        await cut.Find("#compose-body").InputAsync(new() { Value = "See you at 10 AM tomorrow." });
        await cut.Find("form.ds-inbox-modal-body").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Message sent to alex@dashstack.io.");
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
}
