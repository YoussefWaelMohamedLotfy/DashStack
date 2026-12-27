using DashStack.Blazor.Features.Auth.Models;

namespace DashStack.Blazor.Features.Auth.Services;

public interface IAuthService
{
    Task<AuthResult> SignInAsync(LoginRequest request, CancellationToken cancellationToken = default);

    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthResult> RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
}
