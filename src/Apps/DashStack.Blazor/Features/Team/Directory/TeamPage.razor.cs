using DashStack.Blazor.Features.Team.Models;
using DashStack.Blazor.Features.Team.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Team.Directory;

public partial class TeamPage : IDisposable
{
    private CancellationTokenSource? _operationCts;

    [Inject]
    private ITeamService TeamService { get; set; } = default!;

    private IReadOnlyList<TeamMember>? Members { get; set; }
    private IReadOnlyList<string> AvailablePositions { get; set; } = [];
    private IReadOnlyList<string> GenderOptions { get; set; } = [];
    private bool IsAddModalOpen { get; set; }

    protected override async Task OnInitializedAsync()
    {
        AvailablePositions = TeamService.GetAvailablePositions();
        GenderOptions = TeamService.GetGenderOptions();
        await LoadMembersAsync();
    }

    private async Task LoadMembersAsync()
    {
        var cts = await ReplaceOperationCtsAsync();
        var token = cts.Token;

        try
        {
            var members = await TeamService.GetMembersAsync(token);
            if (!token.IsCancellationRequested)
            {
                Members = members;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer operation or component disposal.
        }
    }

    private void OpenAddMemberModal()
    {
        IsAddModalOpen = true;
    }

    private void CloseAddMemberModal()
    {
        IsAddModalOpen = false;
    }

    private async Task HandleAddMemberAsync(AddTeamMemberRequest request)
    {
        var cts = await ReplaceOperationCtsAsync();
        var token = cts.Token;

        try
        {
            await TeamService.AddMemberAsync(request, token);
            var members = await TeamService.GetMembersAsync(token);
            if (!token.IsCancellationRequested)
            {
                Members = members;
                IsAddModalOpen = false;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer operation or component disposal.
        }
    }

    private async Task<CancellationTokenSource> ReplaceOperationCtsAsync()
    {
        var cts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _operationCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        return cts;
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        var cts = Interlocked.Exchange(ref _operationCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
