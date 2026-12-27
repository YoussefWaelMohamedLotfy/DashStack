using DashStack.Blazor.Features.Team.Models;
using DashStack.Blazor.Features.Team.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockTeamServiceTests
{
    [Test]
    public async Task GetMembersAsyncReturnsSeededTeamMembers()
    {
        MockTeamService service = new();

        IReadOnlyList<TeamMember> members = await service.GetMembersAsync();

        await Assert.That(members.Count).IsEqualTo(12);
        await Assert.That(members[0].FullName).IsEqualTo("Jason Price");
        await Assert.That(members[0].Initials).IsEqualTo("JP");
        await Assert.That(members[0].Role).IsEqualTo("Admin");
    }

    [Test]
    public async Task GetAvailablePositionsReturnsExpectedRoles()
    {
        MockTeamService service = new();

        IReadOnlyList<string> positions = service.GetAvailablePositions();

        await Assert.That(positions).IsEquivalentTo(
            ["Admin", "CEO", "CTO", "Lead", "Developer", "Strategist", "Designer", "Manager", "Analyst"],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task AddMemberAsyncAppendsTrimmedMemberToList()
    {
        MockTeamService service = new();
        AddTeamMemberRequest request = new()
        {
            FirstName = "  Ada  ",
            LastName = "  Lovelace  ",
            Email = "  ada@dashstack.io  ",
            PhoneNumber = " +1 555-0199 ",
            Position = " CTO ",
            Gender = "Female",
        };

        TeamMember added = await service.AddMemberAsync(request);
        IReadOnlyList<TeamMember> members = await service.GetMembersAsync();

        await Assert.That(members.Count).IsEqualTo(13);
        await Assert.That(added.Id).IsNotEqualTo(Guid.Empty);
        await Assert.That(added.FullName).IsEqualTo("Ada Lovelace");
        await Assert.That(added.Initials).IsEqualTo("AL");
        await Assert.That(added.Email).IsEqualTo("ada@dashstack.io");
        await Assert.That(added.Role).IsEqualTo("CTO");
        await Assert.That(added.PhoneNumber).IsEqualTo("+1 555-0199");
        await Assert.That(members[^1]).IsEqualTo(added);
    }

    [Test]
    public async Task GetMembersAsyncHonorsCancelledToken()
    {
        MockTeamService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetMembersAsync(cts.Token))
            .Throws<OperationCanceledException>();
    }

    [Test]
    public async Task AddMemberAsyncHonorsCancelledToken()
    {
        MockTeamService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        AddTeamMemberRequest request = new()
        {
            FirstName = "Grace",
            LastName = "Hopper",
            Email = "grace@dashstack.io",
            PhoneNumber = "+1 555-0142",
            Position = "Lead",
            Gender = "Female",
        };

        await Assert.That(() => service.AddMemberAsync(request, cts.Token))
            .Throws<OperationCanceledException>();
    }

    [Test]
    public async Task AddMemberAsyncThrowsForNullRequest()
    {
        MockTeamService service = new();

        await Assert.That(() => service.AddMemberAsync(null!))
            .Throws<ArgumentNullException>();
    }
}
