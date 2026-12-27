using DashStack.Blazor.Features.Pricing.Models;

namespace DashStack.Blazor.Features.Pricing.Services;

public interface IPricingService
{
    Task<IReadOnlyList<PricingPlan>> GetPlansAsync(
        BillingCycle billingCycle,
        CancellationToken cancellationToken = default);
}
