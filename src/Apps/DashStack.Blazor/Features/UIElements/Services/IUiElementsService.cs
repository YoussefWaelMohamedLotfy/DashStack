using DashStack.Blazor.Features.UIElements.Models;

namespace DashStack.Blazor.Features.UIElements.Services;

public interface IUiElementsService
{
    IReadOnlyList<string> GetAvailableFilters();

    Task<UiElementsSnapshot> GetSnapshotAsync(string filter, CancellationToken cancellationToken = default);
}
