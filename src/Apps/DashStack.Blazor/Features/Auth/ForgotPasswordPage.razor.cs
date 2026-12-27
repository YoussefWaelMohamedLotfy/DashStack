using DashStack.Blazor.Features.Auth.Models;
using DashStack.Blazor.Features.Auth.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Auth;

public partial class ForgotPasswordPage : IDisposable
{
    private CancellationTokenSource? _submitCts;

    [Inject]
    private IAuthService AuthService { get; set; } = default!;

    private ForgotPasswordRequest Request { get; } = new();
    private bool IsSubmitting { get; set; }
    private string? StatusMessage { get; set; }
    private string? ErrorMessage { get; set; }

    private async Task HandleSubmitAsync()
    {
        if (IsSubmitting)
        {
            return;
        }

        IsSubmitting = true;
        StatusMessage = null;
        ErrorMessage = null;

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _submitCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        try
        {
            var result = await AuthService.RequestPasswordResetAsync(Request, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            if (result.Succeeded)
            {
                StatusMessage = result.Message;
            }
            else
            {
                ErrorMessage = string.IsNullOrWhiteSpace(result.Message)
                    ? "Unable to send reset link. Please try again."
                    : result.Message;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer submission or component disposal.
        }
        finally
        {
            if (ReferenceEquals(Interlocked.CompareExchange(ref _submitCts, null, cts), cts))
            {
                cts.Dispose();
            }

            IsSubmitting = false;
        }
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

        var cts = Interlocked.Exchange(ref _submitCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
