using DashStack.Blazor.Features.Team.Models;

namespace DashStack.Blazor.Features.Team.Services;

public interface ITeamService
{
    IReadOnlyList<string> GetAvailablePositions();

    IReadOnlyList<string> GetGenderOptions();

    Task<IReadOnlyList<TeamMember>> GetMembersAsync(CancellationToken cancellationToken = default);

    Task<TeamMember> AddMemberAsync(AddTeamMemberRequest request, CancellationToken cancellationToken = default);
}
