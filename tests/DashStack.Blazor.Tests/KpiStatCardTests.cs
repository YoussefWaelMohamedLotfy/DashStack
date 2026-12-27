using Bunit;

using DashStack.Blazor.Features.Dashboard.Models;
using DashStack.Blazor.Features.Dashboard.Overview;

namespace DashStack.Blazor.Tests;

public sealed class KpiStatCardTests
{
    [Test]
    [Arguments(KpiTone.Users, "ds-kpi-users")]
    [Arguments(KpiTone.Orders, "ds-kpi-orders")]
    [Arguments(KpiTone.Sales, "ds-kpi-sales")]
    [Arguments(KpiTone.Pending, "ds-kpi-pending")]
    public async Task RendersToneClassAndContent(KpiTone tone, string expectedToneClass)
    {
        await using BunitContext context = new();
        KpiStat stat = new(
            Title: "Total User",
            Value: "40,689",
            ChangePercent: "8.5%",
            ChangeLabel: "Up from yesterday",
            IsPositive: true,
            IconClass: "bi-people-fill",
            Tone: tone);

        var cut = context.Render<KpiStatCard>(parameters => parameters.Add(p => p.Stat, stat));

        await Assert.That(cut.Find(".ds-kpi-title").TextContent).IsEqualTo("Total User");
        await Assert.That(cut.Find(".ds-kpi-value").TextContent).IsEqualTo("40,689");
        await Assert.That(cut.Find(".ds-kpi-icon").ClassList).Contains(expectedToneClass);
        await Assert.That(cut.Find(".ds-kpi-trend i").ClassList).Contains("ds-trend-up");
        await Assert.That(cut.Find(".ds-kpi-trend span").TextContent).IsEqualTo("8.5%");
        await Assert.That(cut.Find(".ds-trend-label").TextContent).IsEqualTo("Up from yesterday");
    }

    [Test]
    public async Task RendersDownTrendClassWhenNegative()
    {
        await using BunitContext context = new();
        KpiStat stat = new(
            Title: "Total Sales",
            Value: "$89,000",
            ChangePercent: "4.3%",
            ChangeLabel: "Down from yesterday",
            IsPositive: false,
            IconClass: "bi-graph-up-arrow",
            Tone: KpiTone.Sales);

        var cut = context.Render<KpiStatCard>(parameters => parameters.Add(p => p.Stat, stat));

        await Assert.That(cut.Find(".ds-kpi-trend i").ClassList).Contains("bi-graph-down-arrow");
        await Assert.That(cut.Find(".ds-kpi-trend i").ClassList).Contains("ds-trend-down");
    }
}
