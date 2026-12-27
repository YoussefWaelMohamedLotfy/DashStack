using Bunit;

using DashStack.Blazor.Features.Dashboard.Models;
using DashStack.Blazor.Features.Dashboard.Overview;

namespace DashStack.Blazor.Tests;

public sealed class SalesDetailsChartTests
{
    [Test]
    public async Task RendersSvgPlotPointsAndPeakHighlight()
    {
        await using BunitContext context = new();
        IReadOnlyList<SalesPoint> series =
        [
            new("5k", 20m),
            new("10k", 86m),
            new("15k", 42m),
        ];

        var cut = context.Render<SalesDetailsChart>(parameters => parameters
            .Add(p => p.Series, series)
            .Add(p => p.HighlightValue, "$64,366.77")
            .Add(p => p.SelectedMonth, "October")
            .Add(p => p.Months, ["October", "November"]));

        await Assert.That(cut.FindAll("circle").Count).IsEqualTo(3);
        await Assert.That(cut.Markup).Contains("$64,366.77");
        await Assert.That(cut.FindAll("path").Count).IsEqualTo(2);
    }

    [Test]
    public async Task RendersSafelyWithEmptySeries()
    {
        await using BunitContext context = new();

        var cut = context.Render<SalesDetailsChart>(parameters => parameters
            .Add(p => p.Series, [])
            .Add(p => p.HighlightValue, string.Empty)
            .Add(p => p.SelectedMonth, "October")
            .Add(p => p.Months, ["October"]));

        await Assert.That(cut.FindAll("circle")).IsEmpty();
        await Assert.That(cut.FindAll("path")).IsEmpty();
    }

    [Test]
    public async Task InvokesOnMonthChangedWhenSelectionChanges()
    {
        await using BunitContext context = new();
        string? selected = null;

        var cut = context.Render<SalesDetailsChart>(parameters => parameters
            .Add(p => p.Series, [new("5k", 20m)])
            .Add(p => p.HighlightValue, "$10,000")
            .Add(p => p.SelectedMonth, "October")
            .Add(p => p.Months, ["September", "October", "November"])
            .Add(p => p.OnMonthChanged, month => selected = month));

        await cut.Find("select").ChangeAsync(new() { Value = "September" });

        await Assert.That(selected).IsEqualTo("September");
    }
}
