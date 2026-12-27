using DashStack.Blazor.Features.Dashboard.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockDashboardServiceTests
{
    [Test]
    public async Task GetAvailableMonthsReturnsExpectedOrder()
    {
        MockDashboardService service = new();

        IReadOnlyList<string> months = service.GetAvailableMonths();

        await Assert.That(months).IsEquivalentTo(
            ["September", "October", "November", "December"],
            CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("September", "$58,412.40")]
    [Arguments("October", "$64,366.77")]
    [Arguments("November", "$71,840.25")]
    [Arguments("December", "$84,920.00")]
    public async Task GetDashboardAsyncReturnsSnapshotForKnownMonth(string month, string expectedHighlight)
    {
        MockDashboardService service = new();

        var snapshot = await service.GetDashboardAsync(month);

        await Assert.That(snapshot.Month).IsEqualTo(month);
        await Assert.That(snapshot.HighlightValue).IsEqualTo(expectedHighlight);
        await Assert.That(snapshot.Kpis.Count).IsEqualTo(4);
        await Assert.That(snapshot.SalesSeries.Count).IsEqualTo(12);
        await Assert.That(snapshot.Deals.Count).IsEqualTo(4);
    }

    [Test]
    public async Task GetDashboardAsyncFallsBackToOctoberForUnknownMonth()
    {
        MockDashboardService service = new();

        var snapshot = await service.GetDashboardAsync("January");

        await Assert.That(snapshot.Month).IsEqualTo("October");
        await Assert.That(snapshot.HighlightValue).IsEqualTo("$64,366.77");
    }

    [Test]
    public async Task GetDashboardAsyncHonorsCancelledToken()
    {
        MockDashboardService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetDashboardAsync("October", cts.Token))
            .Throws<OperationCanceledException>();
    }
}
