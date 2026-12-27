using System.Globalization;

using DashStack.Blazor.Features.Pricing.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Pricing.Overview;

public partial class PricingPlanCard
{
    [Parameter, EditorRequired]
    public PricingPlan Plan { get; set; } = default!;

    [Parameter]
    public bool IsSelected { get; set; }

    [Parameter]
    public EventCallback<PricingPlan> OnSelectPlan { get; set; }

    [Parameter]
    public EventCallback<PricingPlan> OnStartTrial { get; set; }

    private string HeadingId => $"pricing-tier-{Plan.Id}";

    private string FormattedPrice => Plan.Price.ToString("$0.00", CultureInfo.InvariantCulture);

    private string PriceAriaLabel => $"{FormattedPrice} {Plan.BillingLabel}";

    private string CardCssClass => (IsSelected, Plan.IsFeatured) switch
    {
        (true, _) => "ds-card ds-pricing-card ds-pricing-card-selected",
        (false, true) => "ds-card ds-pricing-card ds-pricing-card-featured",
        _ => "ds-card ds-pricing-card",
    };

    private string ButtonCssClass => Plan.IsFeatured
        ? "btn ds-pricing-btn ds-pricing-btn-primary"
        : "btn ds-pricing-btn ds-pricing-btn-outline";

    private Task HandleSelectAsync() => OnSelectPlan.InvokeAsync(Plan);

    private Task HandleStartTrialAsync() => OnStartTrial.InvokeAsync(Plan);
}
