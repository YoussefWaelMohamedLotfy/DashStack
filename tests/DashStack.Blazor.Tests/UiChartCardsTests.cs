using Bunit;

using DashStack.Blazor.Features.UIElements.Charts;
using DashStack.Blazor.Features.UIElements.Models;

namespace DashStack.Blazor.Tests;

public sealed class UiChartCardsTests
{
    [Test]
    public async Task BarChartCardRendersSvgBarsAndHandlesEmptyData()
    {
        await using BunitContext context = new();
        IReadOnlyList<BarChartWidget> charts =
        [
            new(
                "Sample Bars",
                "Weekly",
                [
                    new("M", 40m, "var(--ds-primary)"),
                    new("T", 80m, "var(--ds-success)"),
                ],
                100m),
            new("Empty Bars", "None", [], 100m),
        ];

        var cut = context.Render<BarChartCard>(parameters => parameters
            .Add(p => p.Charts, charts));

        await Assert.That(cut.FindAll("rect.ds-ui-bar-rect").Count).IsEqualTo(2);
        await Assert.That(cut.Markup).Contains("Sample Bars");
        await Assert.That(cut.Markup).Contains("Empty Bars");
    }

    [Test]
    public async Task PieChartCardRendersSlicesForMultiSliceAndCircleForSingleSlice()
    {
        await using BunitContext context = new();
        IReadOnlyList<PieChartWidget> charts =
        [
            new(
                "Multi Slice",
                "Split",
                [
                    new("A", 60m, "var(--ds-primary)"),
                    new("B", 40m, "var(--ds-success)"),
                ]),
            new(
                "Single Slice",
                "Full",
                [
                    new("Only", 100m, "var(--ds-warning)"),
                ]),
        ];

        var cut = context.Render<PieChartCard>(parameters => parameters
            .Add(p => p.Charts, charts));

        await Assert.That(cut.FindAll("path.ds-ui-pie-slice").Count).IsEqualTo(2);
        await Assert.That(cut.FindAll("circle").Count).IsEqualTo(1);
        await Assert.That(cut.FindAll("li.ds-ui-legend-item").Count).IsEqualTo(3);
    }

    [Test]
    public async Task DonutChartCardRendersArcsCenterLabelAndLegend()
    {
        await using BunitContext context = new();
        IReadOnlyList<DonutChartWidget> charts =
        [
            new(
                "Storage",
                "78%",
                "Used",
                [
                    new("Media", 50m, "var(--ds-primary)"),
                    new("Other", 28m, "var(--ds-kpi-users-fg)"),
                    new("Free", 22m, "var(--ds-surface-subtle)"),
                ]),
        ];

        var cut = context.Render<DonutChartCard>(parameters => parameters
            .Add(p => p.Charts, charts));

        await Assert.That(cut.FindAll("circle.ds-ui-donut-arc").Count).IsEqualTo(3);
        await Assert.That(cut.Markup).Contains("78%");
        await Assert.That(cut.Markup).Contains("Used");
        await Assert.That(cut.FindAll("li.ds-ui-legend-item").Count).IsEqualTo(3);
    }
}
