using DashStack.Blazor.Features.Auth.Models;

namespace DashStack.Blazor.Features.Auth.Services;

public sealed class MockAuthService : IAuthService
{
    public Task<AuthResult> SignInAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(new AuthResult(
            Succeeded: true,
            Message: "Signed in successfully.",
            RedirectRoute: "/"));
    }

    public Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(new AuthResult(
            Succeeded: true,
            Message: "Account created successfully.",
            RedirectRoute: "/"));
    }

    public Task<AuthResult> RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(new AuthResult(
            Succeeded: true,
            Message: "Password reset link sent.",
            RedirectRoute: "/forgot-password"));
    }
}
