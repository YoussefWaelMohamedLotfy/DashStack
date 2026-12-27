using System.Globalization;

namespace DashStack.Blazor.Features.Pricing.Models;

public enum BillingCycle
{
    Monthly,
    Annual,
}

public sealed record PricingFeature(
    string Name,
    bool IsIncluded);

public sealed record PricingPlan(
    string Id,
    string Name,
    decimal Price,
    string BillingLabel,
    bool IsFeatured,
    string CtaText,
    string TrialText,
    IReadOnlyList<PricingFeature> Features)
{
    public string FormattedPrice => Price.ToString("$#,##0.00", CultureInfo.InvariantCulture);
}
