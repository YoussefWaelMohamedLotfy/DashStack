using DashStack.Blazor.Features.UIElements.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockUiElementsServiceTests
{
    [Test]
    public async Task GetAvailableFiltersReturnsExpectedOrder()
    {
        MockUiElementsService service = new();

        IReadOnlyList<string> filters = service.GetAvailableFilters();

        await Assert.That(filters).IsEquivalentTo(
            ["Charts", "Bar Chart", "Pie Chart", "Donut Chart"],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetSnapshotAsyncReturnsAllChartGroupsForDefaultFilter()
    {
        MockUiElementsService service = new();

        var snapshot = await service.GetSnapshotAsync("Charts");

        await Assert.That(snapshot.Filter).IsEqualTo("Charts");
        await Assert.That(snapshot.BarCharts.Count).IsEqualTo(4);
        await Assert.That(snapshot.PieCharts.Count).IsEqualTo(4);
        await Assert.That(snapshot.DonutCharts.Count).IsEqualTo(4);
    }

    [Test]
    [Arguments("Bar Chart", 4, 0, 0)]
    [Arguments("Pie Chart", 0, 4, 0)]
    [Arguments("Donut Chart", 0, 0, 4)]
    public async Task GetSnapshotAsyncFiltersToSelectedChartGroup(
        string filter,
        int expectedBars,
        int expectedPies,
        int expectedDonuts)
    {
        MockUiElementsService service = new();

        var snapshot = await service.GetSnapshotAsync(filter);

        await Assert.That(snapshot.Filter).IsEqualTo(filter);
        await Assert.That(snapshot.BarCharts.Count).IsEqualTo(expectedBars);
        await Assert.That(snapshot.PieCharts.Count).IsEqualTo(expectedPies);
        await Assert.That(snapshot.DonutCharts.Count).IsEqualTo(expectedDonuts);
    }

    [Test]
    public async Task GetSnapshotAsyncFallsBackToChartsForUnknownFilter()
    {
        MockUiElementsService service = new();

        var snapshot = await service.GetSnapshotAsync("Unknown");

        await Assert.That(snapshot.Filter).IsEqualTo("Charts");
        await Assert.That(snapshot.BarCharts.Count).IsEqualTo(4);
        await Assert.That(snapshot.PieCharts.Count).IsEqualTo(4);
        await Assert.That(snapshot.DonutCharts.Count).IsEqualTo(4);
    }

    [Test]
    public async Task GetSnapshotAsyncHonorsCancelledToken()
    {
        MockUiElementsService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetSnapshotAsync("Charts", cts.Token))
            .Throws<OperationCanceledException>();
    }
}
