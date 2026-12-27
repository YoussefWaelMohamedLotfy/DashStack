using Bunit;

using DashStack.Blazor.Features.Pricing.Models;
using DashStack.Blazor.Features.Pricing.Overview;

namespace DashStack.Blazor.Tests;

public sealed class PricingPlanCardTests
{
    [Test]
    public async Task RendersFeaturedPlanWithPrimaryButtonAndDimmedFeatures()
    {
        await using BunitContext context = new();
        PricingPlan plan = new(
            "standard",
            "Standard",
            49.99m,
            "Monthly Charge",
            true,
            "Get Started",
            "Start Your 30 Day Free Trial",
            [
                new("Free Setup", true),
                new("Bandwidth Limit 10 GB", true),
                new("Plugins Integration", false),
            ]);

        var cut = context.Render<PricingPlanCard>(parameters => parameters
            .Add(p => p.Plan, plan));

        await Assert.That(cut.Find("h2").TextContent).IsEqualTo("Standard");
        await Assert.That(cut.Find(".ds-pricing-price").TextContent).IsEqualTo("$49.99");
        await Assert.That(cut.Find(".ds-pricing-btn").ClassList).Contains("ds-pricing-btn-primary");
        await Assert.That(cut.FindAll(".ds-pricing-feature-excluded").Count).IsEqualTo(1);
    }

    [Test]
    public async Task InvokesSelectAndTrialCallbacks()
    {
        await using BunitContext context = new();
        PricingPlan plan = new(
            "basic",
            "Basic",
            14.99m,
            "Monthly Charge",
            false,
            "Get Started",
            "Start Your 30 Day Free Trial",
            [new("Free Setup", true)]);

        PricingPlan? selected = null;
        PricingPlan? trialPlan = null;

        var cut = context.Render<PricingPlanCard>(parameters => parameters
            .Add(p => p.Plan, plan)
            .Add(p => p.OnSelectPlan, p => selected = p)
            .Add(p => p.OnStartTrial, p => trialPlan = p));

        await cut.Find(".ds-pricing-btn").ClickAsync();
        await cut.Find(".ds-pricing-trial-link").ClickAsync();

        await Assert.That(selected).IsEqualTo(plan);
        await Assert.That(trialPlan).IsEqualTo(plan);
        await Assert.That(cut.Find(".ds-pricing-btn").ClassList).Contains("ds-pricing-btn-outline");
    }

    [Test]
    public async Task FormatsPricesOverOneThousandWithThousandsSeparator()
    {
        await using BunitContext context = new();
        PricingPlan plan = new(
            "enterprise",
            "Enterprise",
            1299.5m,
            "Annual Charge (per month)",
            false,
            "Get Started",
            "Start Your 14 Day Free Trial",
            [new("Custom SLA", true)]);

        var cut = context.Render<PricingPlanCard>(parameters => parameters
            .Add(p => p.Plan, plan));

        await Assert.That(cut.Find(".ds-pricing-price").TextContent).IsEqualTo("$1,299.50");
    }
}
