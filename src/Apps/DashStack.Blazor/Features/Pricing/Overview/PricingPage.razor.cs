using System.Globalization;

using DashStack.Blazor.Features.Pricing.Models;
using DashStack.Blazor.Features.Pricing.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Pricing.Overview;

public partial class PricingPage : IDisposable
{
    private CancellationTokenSource? _loadCts;

    [Inject]
    private IPricingService PricingService { get; set; } = default!;

    private BillingCycle SelectedCycle { get; set; } = BillingCycle.Monthly;
    private IReadOnlyList<PricingPlan> Plans { get; set; } = [];
    private string? SelectedPlanId { get; set; }
    private string? FeedbackMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadPlansAsync(SelectedCycle);
    }

    private async Task ChangeBillingCycleAsync(BillingCycle billingCycle)
    {
        if (SelectedCycle == billingCycle)
        {
            return;
        }

        await LoadPlansAsync(billingCycle);
    }

    private async Task LoadPlansAsync(BillingCycle billingCycle)
    {
        SelectedCycle = billingCycle;

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var plans = await PricingService.GetPlansAsync(billingCycle, token);
            if (!token.IsCancellationRequested && SelectedCycle == billingCycle)
            {
                Plans = plans;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer billing cycle selection or component disposal.
        }
    }

    private void HandleSelectPlan(PricingPlan plan)
    {
        SelectedPlanId = plan.Id;
        var formattedPrice = plan.Price.ToString("$0.00", CultureInfo.InvariantCulture);
        FeedbackMessage = $"You selected the {plan.Name} plan ({formattedPrice} - {plan.BillingLabel}).";
    }

    private void HandleStartTrial(PricingPlan plan)
    {
        SelectedPlanId = plan.Id;
        FeedbackMessage = $"Your 30-day free trial for the {plan.Name} plan is ready to begin.";
    }

    private void DismissFeedback() => FeedbackMessage = null;

    private bool IsPlanSelected(PricingPlan plan) =>
        string.Equals(SelectedPlanId, plan.Id, StringComparison.Ordinal);

    private string IsBillingCycle(BillingCycle billingCycle) =>
        SelectedCycle == billingCycle ? "true" : "false";

    private string GetToggleButtonClass(BillingCycle billingCycle) =>
        SelectedCycle == billingCycle
            ? "ds-billing-option ds-billing-option-active"
            : "ds-billing-option";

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

        var cts = Interlocked.Exchange(ref _loadCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
