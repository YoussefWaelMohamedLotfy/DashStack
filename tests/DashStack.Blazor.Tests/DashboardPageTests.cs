using Bunit;

using DashStack.Blazor.Features.Dashboard.Overview;
using DashStack.Blazor.Features.Dashboard.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class DashboardPageTests
{
    [Test]
    public async Task LoadsOctoberSnapshotOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IDashboardService, MockDashboardService>();

        var cut = context.Render<DashboardPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Dashboard");
        await Assert.That(cut.FindAll(".ds-kpi-card").Count).IsEqualTo(4);
        await Assert.That(cut.Markup).Contains("40,689");
        await Assert.That(cut.Markup).Contains("$64,366.77");
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(4);
    }

    [Test]
    public async Task ChangingMonthUpdatesDisplayedMetricsAndChart()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IDashboardService, MockDashboardService>();

        var cut = context.Render<DashboardPage>();

        await cut.Find("select[aria-label='Select sales month']").ChangeAsync(new() { Value = "December" });

        await Assert.That(cut.Markup).Contains("45,108");
        await Assert.That(cut.Markup).Contains("$84,920.00");
    }
}
