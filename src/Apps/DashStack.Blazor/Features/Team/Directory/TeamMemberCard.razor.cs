using DashStack.Blazor.Features.Team.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Team.Directory;

public partial class TeamMemberCard
{
    private static readonly string[] ToneClasses =
    [
        "ds-avatar-primary",
        "ds-avatar-users",
        "ds-avatar-sales",
        "ds-avatar-orders",
        "ds-avatar-pending",
    ];

    [Parameter, EditorRequired]
    public TeamMember Member { get; set; } = default!;

    [Parameter]
    public int ToneIndex { get; set; }

    private string AvatarToneClass => ToneClasses[Math.Abs(ToneIndex) % ToneClasses.Length];
}
