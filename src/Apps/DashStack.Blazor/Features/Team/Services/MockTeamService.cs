using DashStack.Blazor.Features.Team.Models;

namespace DashStack.Blazor.Features.Team.Services;

public sealed class MockTeamService : ITeamService
{
    private static readonly string[] Positions =
    [
        "Admin",
        "CEO",
        "CTO",
        "Lead",
        "Developer",
        "Strategist",
        "Designer",
        "Manager",
        "Analyst",
    ];

    private static readonly string[] GenderOptions =
    [
        "Female",
        "Male",
        "Non-binary",
        "Prefer not to say",
    ];

    private readonly List<TeamMember> _members =
    [
        new(Guid.Parse("11111111-1111-1111-1111-111111111101"), "Jason", "Price", "Admin", "janick.parisian@yahoo.com", "+1 555-0101", "Male"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111102"), "Jukkoe", "Sisao", "CEO", "sibyl.kozey@gmail.com", "+1 555-0102", "Female"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111103"), "Harriet", "King", "CTO", "nadia.block@hotmail.com", "+1 555-0103", "Female"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111104"), "Lenora", "Benson", "Lead", "feil.wallace@kunde.us", "+1 555-0104", "Female"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111105"), "Olivia", "Reese", "Strategist", "kemmer.hattie@cremin.us", "+1 555-0105", "Female"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111106"), "Bertha", "Valdez", "CEO", "loraine.koelpin@tromp.io", "+1 555-0106", "Female"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111107"), "Harriett", "Payne", "Designer", "nannie.west@estrella.tv", "+1 555-0107", "Female"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111108"), "George", "Bryant", "Developer", "delmer.kling@gmail.com", "+1 555-0108", "Male"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111109"), "Lily", "French", "Strategist", "lucienne.herman@hotmail.com", "+1 555-0109", "Female"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111110"), "Howard", "Adkins", "CEO", "wiegand.leonor@huel.biz", "+1 555-0110", "Male"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Earl", "Bowman", "Lead", "waino.altenwerth@nicolette.tv", "+1 555-0111", "Male"),
        new(Guid.Parse("11111111-1111-1111-1111-111111111112"), "Patrick", "Padilla", "Developer", "octavia.nienow@gleichner.net", "+1 555-0112", "Male"),
    ];

    public IReadOnlyList<string> GetAvailablePositions() => Positions;

    public IReadOnlyList<string> GetGenderOptions() => GenderOptions;

    public Task<IReadOnlyList<TeamMember>> GetMembersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<TeamMember> snapshot = [.. _members];
        return Task.FromResult(snapshot);
    }

    public Task<TeamMember> AddMemberAsync(AddTeamMemberRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        TeamMember member = new(
            Id: Guid.NewGuid(),
            FirstName: request.FirstName.Trim(),
            LastName: request.LastName.Trim(),
            Role: request.Position.Trim(),
            Email: request.Email.Trim(),
            PhoneNumber: request.PhoneNumber.Trim(),
            Gender: request.Gender.Trim());

        _members.Add(member);
        return Task.FromResult(member);
    }
}
