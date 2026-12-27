using DashStack.Blazor.Features.Settings.Models;

namespace DashStack.Blazor.Features.Settings.Services;

public interface ISettingsService
{
    Task<GeneralSettings> GetSettingsAsync(CancellationToken cancellationToken = default);

    Task SaveSettingsAsync(GeneralSettings settings, CancellationToken cancellationToken = default);
}
