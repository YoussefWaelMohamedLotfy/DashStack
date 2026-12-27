using DashStack.Blazor.Features.Settings.Models;
using DashStack.Blazor.Features.Settings.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace DashStack.Blazor.Features.Settings.General;

public partial class SettingsPage : IDisposable
{
    private const long MaxLogoSizeBytes = 2 * 1024 * 1024;

    private static readonly HashSet<string> AllowedLogoContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/webp",
        "image/svg+xml",
    };

    private CancellationTokenSource? _operationCts;

    [Inject]
    private ISettingsService SettingsService { get; set; } = default!;

    private GeneralSettingsFormModel? FormModel { get; set; }
    private bool IsSaving { get; set; }
    private string? StatusMessage { get; set; }
    private bool IsErrorStatus { get; set; }
    private string? LogoErrorMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var token = ResetCancellationTokenSource();

        try
        {
            var settings = await SettingsService.GetSettingsAsync(token);
            if (!token.IsCancellationRequested)
            {
                FormModel = GeneralSettingsFormModel.FromSettings(settings);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by component disposal or a newer operation.
        }
    }

    private async Task HandleLogoSelectedAsync(InputFileChangeEventArgs args)
    {
        if (FormModel is null)
        {
            return;
        }

        LogoErrorMessage = null;
        var file = args.File;

        if (!AllowedLogoContentTypes.Contains(file.ContentType))
        {
            LogoErrorMessage = "Please upload a PNG, JPEG, WebP, or SVG image.";
            return;
        }

        if (file.Size > MaxLogoSizeBytes)
        {
            LogoErrorMessage = "Logo image must be 2 MB or smaller.";
            return;
        }

        var token = ResetCancellationTokenSource();

        try
        {
            await using var stream = file.OpenReadStream(MaxLogoSizeBytes, token);
            using MemoryStream buffer = new();
            await stream.CopyToAsync(buffer, token);

            if (!token.IsCancellationRequested)
            {
                FormModel.LogoFileName = file.Name;
                FormModel.LogoPreviewSource = $"data:{file.ContentType};base64,{Convert.ToBase64String(buffer.ToArray())}";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by component disposal or a newer operation.
        }
        catch (IOException)
        {
            LogoErrorMessage = "Unable to read the selected logo file. Please try again.";
        }
    }

    private void RemoveLogo()
    {
        if (FormModel is null)
        {
            return;
        }

        FormModel.LogoFileName = null;
        FormModel.LogoPreviewSource = null;
        LogoErrorMessage = null;
    }

    private async Task HandleSaveAsync()
    {
        if (FormModel is null || IsSaving)
        {
            return;
        }

        IsSaving = true;
        StatusMessage = null;
        IsErrorStatus = false;

        var token = ResetCancellationTokenSource();

        try
        {
            await SettingsService.SaveSettingsAsync(FormModel.ToSettings(), token);
            if (!token.IsCancellationRequested)
            {
                StatusMessage = "Settings saved successfully.";
                IsErrorStatus = false;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by component disposal or a newer operation.
        }
        catch (InvalidOperationException)
        {
            StatusMessage = "Unable to save settings. Please try again.";
            IsErrorStatus = true;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void DismissStatus()
    {
        StatusMessage = null;
        IsErrorStatus = false;
    }

    private CancellationToken ResetCancellationTokenSource()
    {
        var cts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _operationCts, cts);
        if (previousCts is not null)
        {
            previousCts.Cancel();
            previousCts.Dispose();
        }

        return cts.Token;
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
