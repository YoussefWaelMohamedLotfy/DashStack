using DashStack.Blazor.Features.Pricing.Models;

namespace DashStack.Blazor.Features.Pricing.Services;

public sealed class MockPricingService : IPricingService
{
    private static readonly IReadOnlyList<PricingFeature> BasicFeatures =
    [
        new("Free Setup", true),
        new("Bandwidth Limit 10 GB", true),
        new("20 User Connection", true),
        new("Analytics Report", false),
        new("Public API Access", false),
        new("Plugins Integration", false),
        new("Custom Content Management", false),
    ];

    private static readonly IReadOnlyList<PricingFeature> StandardFeatures =
    [
        new("Free Setup", true),
        new("Bandwidth Limit 10 GB", true),
        new("20 User Connection", true),
        new("Analytics Report", true),
        new("Public API Access", true),
        new("Plugins Integration", false),
        new("Custom Content Management", false),
    ];

    private static readonly IReadOnlyList<PricingFeature> PremiumFeatures =
    [
        new("Free Setup", true),
        new("Bandwidth Limit 10 GB", true),
        new("20 User Connection", true),
        new("Analytics Report", true),
        new("Public API Access", true),
        new("Plugins Integration", true),
        new("Custom Content Management", true),
    ];

    public Task<IReadOnlyList<PricingPlan>> GetPlansAsync(
        BillingCycle billingCycle,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<PricingPlan> plans = billingCycle switch
        {
            BillingCycle.Annual =>
            [
                new("basic", "Basic", 11.99m, "Annual Charge (per month)", false, "Get Started", "Start Your 30 Day Free Trial", BasicFeatures),
                new("standard", "Standard", 39.99m, "Annual Charge (per month)", true, "Get Started", "Start Your 30 Day Free Trial", StandardFeatures),
                new("premium", "Premium", 71.99m, "Annual Charge (per month)", false, "Get Started", "Start Your 30 Day Free Trial", PremiumFeatures),
            ],
            _ =>
            [
                new("basic", "Basic", 14.99m, "Monthly Charge", false, "Get Started", "Start Your 30 Day Free Trial", BasicFeatures),
                new("standard", "Standard", 49.99m, "Monthly Charge", true, "Get Started", "Start Your 30 Day Free Trial", StandardFeatures),
                new("premium", "Premium", 89.99m, "Monthly Charge", false, "Get Started", "Start Your 30 Day Free Trial", PremiumFeatures),
            ],
        };

        return Task.FromResult(plans);
    }
}
