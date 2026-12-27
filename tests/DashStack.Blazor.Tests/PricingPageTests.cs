using Bunit;

using DashStack.Blazor.Features.Pricing.Overview;
using DashStack.Blazor.Features.Pricing.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class PricingPageTests
{
    [Test]
    public async Task LoadsThreeMonthlyPricingTiersOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IPricingService, MockPricingService>();

        var cut = context.Render<PricingPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Pricing");
        await Assert.That(cut.FindAll(".ds-pricing-card").Count).IsEqualTo(3);
        await Assert.That(cut.Markup).Contains("$14.99");
        await Assert.That(cut.Markup).Contains("$49.99");
        await Assert.That(cut.Markup).Contains("$89.99");
        await Assert.That(cut.Markup).Contains("Monthly Charge");
    }

    [Test]
    public async Task TogglingAnnualUpdatesDisplayedPricesAndLabel()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IPricingService, MockPricingService>();

        var cut = context.Render<PricingPage>();

        await cut.FindAll(".ds-billing-option")[1].ClickAsync();

        await Assert.That(cut.Markup).Contains("$11.99");
        await Assert.That(cut.Markup).Contains("$39.99");
        await Assert.That(cut.Markup).Contains("$71.99");
        await Assert.That(cut.Markup).Contains("Annual Charge (per month)");
    }

    [Test]
    public async Task SelectingPlanDisplaysAndDismissesFeedbackBanner()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IPricingService, MockPricingService>();

        var cut = context.Render<PricingPage>();

        await cut.Find("button[aria-label='Get Started with Standard plan']").ClickAsync();

        await Assert.That(cut.Find(".ds-pricing-banner").TextContent).Contains("Standard plan ($49.99 - Monthly Charge)");

        await cut.Find("button[aria-label='Dismiss plan notification']").ClickAsync();

        await Assert.That(cut.FindAll(".ds-pricing-banner").Count).IsEqualTo(0);
    }

    [Test]
    public async Task StartingTrialDisplaysTrialFeedbackBanner()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IPricingService, MockPricingService>();

        var cut = context.Render<PricingPage>();

        await cut.Find("button[aria-label='Start Your 30 Day Free Trial for Premium plan']").ClickAsync();

        await Assert.That(cut.Find(".ds-pricing-banner").TextContent)
            .Contains("Your trial for the Premium plan (Start Your 30 Day Free Trial) is ready to begin.");
    }
}
