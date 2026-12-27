using Bunit;

using DashStack.Blazor.Features.Team.Directory;
using DashStack.Blazor.Features.Team.Models;

namespace DashStack.Blazor.Tests;

public sealed class TeamMemberCardTests
{
    [Test]
    public async Task RendersInitialsNameRoleAndMailtoLink()
    {
        await using BunitContext context = new();
        TeamMember member = new(
            Guid.NewGuid(),
            "Harriet",
            "King",
            "CTO",
            "harriet.king@dashstack.io",
            "+1 555-0103",
            "Female");

        var cut = context.Render<TeamMemberCard>(parameters => parameters
            .Add(component => component.Member, member)
            .Add(component => component.ToneIndex, 1));

        await Assert.That(cut.Find(".ds-team-avatar").TextContent).IsEqualTo("HK");
        await Assert.That(cut.Find(".ds-team-name").TextContent).IsEqualTo("Harriet King");
        await Assert.That(cut.Find(".ds-team-role").TextContent).IsEqualTo("CTO");
        await Assert.That(cut.Find("a.ds-team-email").GetAttribute("href"))
            .IsEqualTo("mailto:harriet.king@dashstack.io");
    }

    [Test]
    public async Task HandlesSingleNameInitialsSafely()
    {
        await using BunitContext context = new();
        TeamMember member = new(
            Guid.NewGuid(),
            "Cher",
            string.Empty,
            "Admin",
            "cher@dashstack.io",
            "+1 555-0190",
            "Female");

        var cut = context.Render<TeamMemberCard>(parameters => parameters
            .Add(component => component.Member, member));

        await Assert.That(cut.Find(".ds-team-avatar").TextContent).IsEqualTo("C");
        await Assert.That(cut.Find(".ds-team-name").TextContent).IsEqualTo("Cher");
    }
}
