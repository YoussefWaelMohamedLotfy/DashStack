using DashStack.Blazor.Features.Auth.Models;
using DashStack.Blazor.Features.Auth.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Auth;

public partial class ForgotPasswordPage
{
    [Inject]
    private IAuthService AuthService { get; set; } = default!;

    private ForgotPasswordRequest Request { get; } = new();
    private bool IsSubmitting { get; set; }
    private string? StatusMessage { get; set; }

    private async Task HandleSubmitAsync()
    {
        IsSubmitting = true;
        StatusMessage = null;
        try
        {
            var result = await AuthService.RequestPasswordResetAsync(Request);
            if (result.Succeeded)
            {
                StatusMessage = result.Message;
            }
        }
        finally
        {
            IsSubmitting = false;
        }
    }
}
