using DashStack.Blazor.Features.UIElements.Models;

namespace DashStack.Blazor.Features.UIElements.Services;

public sealed class MockUiElementsService : IUiElementsService
{
    public const string DefaultFilter = "Charts";

    private static readonly string[] Filters = [DefaultFilter, "Bar Chart", "Pie Chart", "Donut Chart"];

    private static readonly IReadOnlyList<BarChartWidget> DefaultBarCharts =
    [
        new(
            Title: "Revenue Pulse",
            Subtitle: "Weekly totals",
            Bars:
            [
                new("M", 48m, "var(--ds-primary)"),
                new("T", 72m, "var(--ds-primary)"),
                new("W", 56m, "var(--ds-primary)"),
                new("T", 88m, "var(--ds-primary-hover)"),
                new("F", 64m, "var(--ds-primary)"),
                new("S", 92m, "var(--ds-primary)"),
                new("S", 58m, "var(--ds-primary)"),
            ],
            MaxValue: 100m),
        new(
            Title: "Conversion Rate",
            Subtitle: "By channel",
            Bars:
            [
                new("A", 62m, "var(--ds-success)"),
                new("B", 84m, "var(--ds-kpi-sales-fg)"),
                new("C", 45m, "var(--ds-success)"),
                new("D", 76m, "var(--ds-kpi-sales-fg)"),
                new("E", 91m, "var(--ds-success)"),
                new("F", 54m, "var(--ds-kpi-sales-fg)"),
            ],
            MaxValue: 100m),
        new(
            Title: "Campaign Mix",
            Subtitle: "Active spend",
            Bars:
            [
                new("Q1", 70m, "var(--ds-kpi-users-fg)"),
                new("Q2", 52m, "var(--ds-kpi-pending-fg)"),
                new("Q3", 86m, "var(--ds-kpi-users-fg)"),
                new("Q4", 68m, "var(--ds-kpi-pending-fg)"),
                new("Q5", 94m, "var(--ds-kpi-users-fg)"),
            ],
            MaxValue: 100m),
        new(
            Title: "Status Volume",
            Subtitle: "Last 30 days",
            Bars:
            [
                new("New", 74m, "var(--ds-primary)"),
                new("Ok", 90m, "var(--ds-success)"),
                new("Wait", 42m, "var(--ds-warning)"),
                new("Err", 28m, "var(--ds-danger)"),
                new("Vip", 65m, "var(--ds-kpi-users-fg)"),
            ],
            MaxValue: 100m),
    ];

    private static readonly IReadOnlyList<PieChartWidget> DefaultPieCharts =
    [
        new(
            Title: "Traffic Sources",
            Subtitle: "Acquisition share",
            Slices:
            [
                new("Direct", 42m, "var(--ds-primary)"),
                new("Organic", 28m, "var(--ds-kpi-users-fg)"),
                new("Referral", 18m, "var(--ds-success)"),
                new("Social", 12m, "var(--ds-warning)"),
            ]),
        new(
            Title: "Device Split",
            Subtitle: "Session share",
            Slices:
            [
                new("Desktop", 56m, "var(--ds-primary)"),
                new("Mobile", 31m, "var(--ds-kpi-pending-fg)"),
                new("Tablet", 13m, "var(--ds-kpi-sales-fg)"),
            ]),
        new(
            Title: "Order Channels",
            Subtitle: "Fulfillment mix",
            Slices:
            [
                new("Web", 48m, "var(--ds-kpi-users-fg)"),
                new("App", 32m, "var(--ds-danger-accent)"),
                new("Store", 20m, "var(--ds-warning)"),
            ]),
        new(
            Title: "Revenue Mix",
            Subtitle: "By product line",
            Slices:
            [
                new("Hardware", 45m, "var(--ds-success)"),
                new("Software", 35m, "var(--ds-primary)"),
                new("Services", 20m, "var(--ds-kpi-orders-fg)"),
            ]),
    ];

    private static readonly IReadOnlyList<DonutChartWidget> DefaultDonutCharts =
    [
        new(
            Title: "Storage Used",
            CenterValue: "78%",
            CenterLabel: "Used",
            Slices:
            [
                new("Media", 44m, "var(--ds-primary)"),
                new("Backups", 34m, "var(--ds-kpi-users-fg)"),
                new("Free", 22m, "var(--ds-surface-subtle)"),
            ]),
        new(
            Title: "Task Progress",
            CenterValue: "84%",
            CenterLabel: "Done",
            Slices:
            [
                new("Done", 58m, "var(--ds-success)"),
                new("Review", 26m, "var(--ds-warning)"),
                new("Open", 16m, "var(--ds-danger)"),
            ]),
        new(
            Title: "Customer Split",
            CenterValue: "62%",
            CenterLabel: "Repeat",
            Slices:
            [
                new("Repeat", 62m, "var(--ds-kpi-users-fg)"),
                new("New", 25m, "var(--ds-kpi-pending-fg)"),
                new("Trial", 13m, "var(--ds-kpi-sales-fg)"),
            ]),
        new(
            Title: "Budget Share",
            CenterValue: "$42k",
            CenterLabel: "Total",
            Slices:
            [
                new("Product", 48m, "var(--ds-primary)"),
                new("Growth", 30m, "var(--ds-danger-accent)"),
                new("Ops", 22m, "var(--ds-warning)"),
            ]),
    ];

    public IReadOnlyList<string> GetAvailableFilters() => Filters;

    public Task<UiElementsSnapshot> GetSnapshotAsync(string filter, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = filter switch
        {
            "Bar Chart" => new UiElementsSnapshot("Bar Chart", DefaultBarCharts, [], []),
            "Pie Chart" => new UiElementsSnapshot("Pie Chart", [], DefaultPieCharts, []),
            "Donut Chart" => new UiElementsSnapshot("Donut Chart", [], [], DefaultDonutCharts),
            _ => new UiElementsSnapshot(DefaultFilter, DefaultBarCharts, DefaultPieCharts, DefaultDonutCharts),
        };

        return Task.FromResult(snapshot);
    }
}
