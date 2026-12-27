using DashStack.Blazor.Features.Pricing.Models;
using DashStack.Blazor.Features.Pricing.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockPricingServiceTests
{
    [Test]
    public async Task GetPlansAsyncReturnsExpectedMonthlyTiersInOrder()
    {
        MockPricingService service = new();

        var plans = await service.GetPlansAsync(BillingCycle.Monthly);

        await Assert.That(plans.Select(p => p.Name)).IsEquivalentTo(
            ["Basic", "Standard", "Premium"],
            CollectionOrdering.Matching);
        await Assert.That(plans.Select(p => p.Price)).IsEquivalentTo(
            [14.99m, 49.99m, 89.99m],
            CollectionOrdering.Matching);
        await Assert.That(plans.Single(p => p.Name == "Standard").IsFeatured).IsTrue();
        await Assert.That(plans.Count(p => p.IsFeatured)).IsEqualTo(1);
    }

    [Test]
    public async Task GetPlansAsyncReturnsDiscountedAnnualPrices()
    {
        MockPricingService service = new();

        var plans = await service.GetPlansAsync(BillingCycle.Annual);

        await Assert.That(plans.Select(p => p.Price)).IsEquivalentTo(
            [11.99m, 39.99m, 71.99m],
            CollectionOrdering.Matching);
        await Assert.That(plans.All(p => p.BillingLabel == "Annual Charge (per month)")).IsTrue();
    }

    [Test]
    public async Task GetPlansAsyncReturnsExpectedIncludedFeatureCounts()
    {
        MockPricingService service = new();

        var plans = await service.GetPlansAsync(BillingCycle.Monthly);

        await Assert.That(plans[0].Features.Count).IsEqualTo(7);
        await Assert.That(plans[0].Features.Count(f => f.IsIncluded)).IsEqualTo(3);
        await Assert.That(plans[1].Features.Count(f => f.IsIncluded)).IsEqualTo(5);
        await Assert.That(plans[2].Features.Count(f => f.IsIncluded)).IsEqualTo(7);
    }

    [Test]
    public async Task GetPlansAsyncHonorsCancelledToken()
    {
        MockPricingService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetPlansAsync(BillingCycle.Monthly, cts.Token))
            .Throws<OperationCanceledException>();
    }
}
