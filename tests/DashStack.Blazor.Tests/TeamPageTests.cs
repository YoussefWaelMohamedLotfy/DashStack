using Bunit;

using DashStack.Blazor.Features.Team.Directory;
using DashStack.Blazor.Features.Team.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class TeamPageTests
{
    [Test]
    public async Task RendersTeamHeaderAndSeededCardsOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITeamService, MockTeamService>();

        var cut = context.Render<TeamPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Team");
        await Assert.That(cut.Find("button.ds-primary-btn").TextContent).Contains("Add New Member");
        await Assert.That(cut.FindAll(".ds-team-card").Count).IsEqualTo(12);
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task OpensAddTeamMemberModalAndClosesOnCloseButton()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITeamService, MockTeamService>();

        var cut = context.Render<TeamPage>();

        await cut.Find("button.ds-primary-btn").ClickAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);
        await Assert.That(cut.Find("#add-team-member-title").TextContent).IsEqualTo("Add Team Member");

        await cut.Find("button[aria-label='Close modal']").ClickAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task SubmittingValidMemberFormAppendsCardAndClosesModal()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITeamService, MockTeamService>();

        var cut = context.Render<TeamPage>();

        await cut.Find("button.ds-primary-btn").ClickAsync();

        await cut.Find("#member-first-name").ChangeAsync(new() { Value = "Ada" });
        await cut.Find("#member-last-name").ChangeAsync(new() { Value = "Lovelace" });
        await cut.Find("#member-email").ChangeAsync(new() { Value = "ada@dashstack.io" });
        await cut.Find("#member-phone").ChangeAsync(new() { Value = "+1 555-0199" });
        await cut.Find("#member-position").ChangeAsync(new() { Value = "Developer" });
        await cut.Find("#member-gender").ChangeAsync(new() { Value = "Female" });

        await cut.Find("form.ds-member-form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-team-card").Count).IsEqualTo(13);
        await Assert.That(cut.Markup).Contains("Ada Lovelace");
        await Assert.That(cut.Markup).Contains("ada@dashstack.io");
    }

    [Test]
    public async Task EscapeKeyClosesOpenModal()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITeamService, MockTeamService>();

        var cut = context.Render<TeamPage>();

        await cut.Find("button.ds-primary-btn").ClickAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);

        await cut.Find(".ds-modal-backdrop").KeyDownAsync(Key.Escape);
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
    }
}
