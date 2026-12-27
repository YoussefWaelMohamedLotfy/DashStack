using DashStack.Blazor.Features.Settings.Models;
using DashStack.Blazor.Features.Settings.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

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

    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _themeCts;
    private CancellationTokenSource? _logoCts;
    private CancellationTokenSource? _saveCts;
    private int _disposed;
    private int _logoUploadGeneration;
    private bool? _initialThemeFromBrowser;

    [Inject]
    private ISettingsService SettingsService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    [CascadingParameter(Name = "ThemeChanged")]
    private EventCallback<bool> ThemeChanged { get; set; }

    private GeneralSettingsFormModel? FormModel { get; set; }
    private bool IsSaving { get; set; }
    private bool IsUploadingLogo { get; set; }
    private string? StatusMessage { get; set; }
    private bool IsErrorStatus { get; set; }
    private string? LogoErrorMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (!TryReplaceCts(ref _loadCts, out var token, out var previousCts))
        {
            return;
        }

        await CancelAndDisposeAsync(previousCts);
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var settings = await SettingsService.GetSettingsAsync(token);
            if (!token.IsCancellationRequested)
            {
                var model = GeneralSettingsFormModel.FromSettings(settings);
                if (_initialThemeFromBrowser.HasValue)
                {
                    model.PreferDarkMode = _initialThemeFromBrowser.Value;
                }

                FormModel = model;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by component disposal or a newer load.
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || !TryReplaceCts(ref _themeCts, out var token, out var previousCts))
        {
            return;
        }

        await CancelAndDisposeAsync(previousCts);
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var currentTheme = await JsRuntime.InvokeAsync<string>("dashStackTheme.get", token);
            if (token.IsCancellationRequested || Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            var isDarkMode = string.Equals(currentTheme, "dark", StringComparison.OrdinalIgnoreCase);
            _initialThemeFromBrowser = isDarkMode;

            if (FormModel is not null && FormModel.PreferDarkMode != isDarkMode)
            {
                FormModel.PreferDarkMode = isDarkMode;
                StateHasChanged();
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task HandleLogoSelectedAsync(InputFileChangeEventArgs args)
    {
        if (FormModel is null || Volatile.Read(ref _disposed) != 0)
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

        if (!TryReplaceCts(ref _logoCts, out var token, out var previousCts))
        {
            return;
        }

        await CancelAndDisposeAsync(previousCts);
        if (token.IsCancellationRequested)
        {
            return;
        }

        var uploadGeneration = Interlocked.Increment(ref _logoUploadGeneration);
        IsUploadingLogo = true;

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
            // Superseded by component disposal or a newer logo selection.
        }
        catch (IOException)
        {
            if (!token.IsCancellationRequested)
            {
                LogoErrorMessage = "Unable to read the selected logo file. Please try again.";
            }
        }
        finally
        {
            if (Volatile.Read(ref _logoUploadGeneration) == uploadGeneration)
            {
                IsUploadingLogo = false;
            }
        }
    }

    private void RemoveLogo()
    {
        if (FormModel is null)
        {
            return;
        }

        CancelAndDispose(ref _logoCts);
        Interlocked.Increment(ref _logoUploadGeneration);
        IsUploadingLogo = false;

        FormModel.LogoFileName = null;
        FormModel.LogoPreviewSource = null;
        LogoErrorMessage = null;
    }

    private async Task HandleSaveAsync()
    {
        if (FormModel is null || IsSaving || IsUploadingLogo || Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        if (!TryReplaceCts(ref _saveCts, out var token, out var previousCts))
        {
            return;
        }

        await CancelAndDisposeAsync(previousCts);
        if (token.IsCancellationRequested)
        {
            return;
        }

        IsSaving = true;
        StatusMessage = null;
        IsErrorStatus = false;

        try
        {
            var settingsToSave = FormModel.ToSettings();
            await SettingsService.SaveSettingsAsync(settingsToSave, token);
            if (!token.IsCancellationRequested)
            {
                await ApplyThemeAsync(settingsToSave.PreferDarkMode, token);
                if (!token.IsCancellationRequested)
                {
                    StatusMessage = "Settings saved successfully.";
                    IsErrorStatus = false;
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by component disposal or a newer save.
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

    private async Task ApplyThemeAsync(bool preferDarkMode, CancellationToken cancellationToken)
    {
        var nextTheme = preferDarkMode ? "dark" : "light";
        try
        {
            var applied = await JsRuntime.InvokeAsync<string>("dashStackTheme.set", cancellationToken, nextTheme);
            if (cancellationToken.IsCancellationRequested || Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            var appliedDarkMode = string.Equals(applied, "dark", StringComparison.OrdinalIgnoreCase);

            if (FormModel is not null)
            {
                FormModel.PreferDarkMode = appliedDarkMode;
            }

            if (ThemeChanged.HasDelegate)
            {
                await ThemeChanged.InvokeAsync(appliedDarkMode);
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or OperationCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private void DismissStatus()
    {
        StatusMessage = null;
        IsErrorStatus = false;
    }

    private bool TryReplaceCts(
        ref CancellationTokenSource? field,
        out CancellationToken token,
        out CancellationTokenSource? previousCts)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            token = CancellationToken.None;
            previousCts = null;
            return false;
        }

        var cts = new CancellationTokenSource();
        token = cts.Token;
        previousCts = Interlocked.Exchange(ref field, cts);

        if (Volatile.Read(ref _disposed) != 0)
        {
            var current = Interlocked.Exchange(ref field, null);
            if (ReferenceEquals(current, cts))
            {
                cts.Cancel();
                cts.Dispose();
            }

            CancelAndDispose(ref previousCts);
            token = CancellationToken.None;
            return false;
        }

        return true;
    }

    private static void CancelAndDispose(ref CancellationTokenSource? field)
    {
        var cts = Interlocked.Exchange(ref field, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }

    private static async Task CancelAndDisposeAsync(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        await cts.CancelAsync();
        cts.Dispose();
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        CancelAndDispose(ref _loadCts);
        CancelAndDispose(ref _themeCts);
        CancelAndDispose(ref _logoCts);
        CancelAndDispose(ref _saveCts);
    }
}
