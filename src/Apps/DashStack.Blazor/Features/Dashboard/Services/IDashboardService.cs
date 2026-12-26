using DashStack.Blazor.Features.Dashboard.Models;

namespace DashStack.Blazor.Features.Dashboard.Services;

public interface IDashboardService
{
    IReadOnlyList<string> GetAvailableMonths();

    Task<DashboardSnapshot> GetDashboardAsync(string month, CancellationToken cancellationToken = default);
}
