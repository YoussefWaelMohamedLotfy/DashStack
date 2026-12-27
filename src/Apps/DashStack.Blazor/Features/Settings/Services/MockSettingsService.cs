using DashStack.Blazor.Features.Settings.Models;

namespace DashStack.Blazor.Features.Settings.Services;

public sealed class MockSettingsService : ISettingsService
{
    private readonly Lock _syncLock = new();

    private GeneralSettings _currentSettings = new(
        SiteName: "Bright Web",
        Copyright: "All rights reserved@brightweb",
        SeoTitle: "Bright web is a hybrid dashboard",
        SeoDescription: "Bright web is a hybrid dashboard",
        SeoKeywords: "CEO");

    public Task<GeneralSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_syncLock)
        {
            return Task.FromResult(_currentSettings);
        }
    }

    public Task SaveSettingsAsync(GeneralSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_syncLock)
        {
            _currentSettings = settings;
        }

        return Task.CompletedTask;
    }
}
