using DashStack.Blazor.Features.Auth.Models;
using DashStack.Blazor.Features.Auth.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Auth;

public partial class RegisterPage
{
    [Inject]
    private IAuthService AuthService { get; set; } = default!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;

    private RegisterRequest Request { get; } = new();
    private bool IsSubmitting { get; set; }
    private string? StatusMessage { get; set; }

    private async Task HandleSubmitAsync()
    {
        IsSubmitting = true;
        StatusMessage = null;
        try
        {
            var result = await AuthService.RegisterAsync(Request);
            if (result.Succeeded)
            {
                StatusMessage = result.Message;
                NavigationManager.NavigateTo(result.RedirectRoute);
            }
        }
        finally
        {
            IsSubmitting = false;
        }
    }
}
