using DashStack.Blazor.Features.Team.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DashStack.Blazor.Features.Team.Directory;

public partial class AddTeamMemberModal
{
    private AddTeamMemberRequest _formModel = new();
    private bool _wasOpen;

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter, EditorRequired]
    public IReadOnlyList<string> Positions { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<string> GenderOptions { get; set; } = [];

    [Parameter]
    public EventCallback<AddTeamMemberRequest> OnSubmit { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    protected override void OnParametersSet()
    {
        if (IsOpen && !_wasOpen)
        {
            _formModel = new AddTeamMemberRequest();
        }

        _wasOpen = IsOpen;
    }

    private async Task HandleValidSubmitAsync()
    {
        var submitted = new AddTeamMemberRequest
        {
            FirstName = _formModel.FirstName,
            LastName = _formModel.LastName,
            Email = _formModel.Email,
            PhoneNumber = _formModel.PhoneNumber,
            Position = _formModel.Position,
            Gender = _formModel.Gender,
        };

        await OnSubmit.InvokeAsync(submitted);
        _formModel = new AddTeamMemberRequest();
    }

    private async Task CloseAsync()
    {
        _formModel = new AddTeamMemberRequest();
        await OnClose.InvokeAsync();
    }

    private Task HandleBackdropClickAsync() => CloseAsync();

    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            await CloseAsync();
        }
    }
}
