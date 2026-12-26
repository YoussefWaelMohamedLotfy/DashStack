using DashStack.Blazor.Features.Dashboard.Models;

namespace DashStack.Blazor.Features.Dashboard.Services;

public sealed class MockDashboardService : IDashboardService
{
    private static readonly string[] Months = ["September", "October", "November", "December"];

    private static readonly IReadOnlyList<DealRow> DefaultDeals =
    [
        new("Apple Watch", "bi-smartwatch", "6096 Marjolaine Landing", "12.09.2026 - 12.53 PM", 423, 34295m, DealStatus.Delivered),
        new("MacBook Pro 14\"", "bi-laptop", "8421 Pinehurst Drive", "14.09.2026 - 03.18 PM", 18, 35982m, DealStatus.Pending),
        new("AirPods Max", "bi-headphones", "2114 Meadowbrook Ave", "18.09.2026 - 09.40 AM", 96, 52704m, DealStatus.Delivered),
        new("iPad Air M3", "bi-tablet", "3390 Oakridge Blvd", "21.09.2026 - 05.12 PM", 45, 26955m, DealStatus.Rejected),
    ];

    public IReadOnlyList<string> GetAvailableMonths() => Months;

    public Task<DashboardSnapshot> GetDashboardAsync(string month, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = month switch
        {
            "September" => new DashboardSnapshot(
                Month: "September",
                Kpis:
                [
                    new("Total User", "38,412", "6.2%", "Up from yesterday", true, "bi-people-fill", KpiTone.Users),
                    new("Total Order", "9,840", "1.1%", "Up from past week", true, "bi-box-fill", KpiTone.Orders),
                    new("Total Sales", "$81,250", "2.4%", "Down from yesterday", false, "bi-graph-up-arrow", KpiTone.Sales),
                    new("Total Pending", "2,188", "0.9%", "Up from yesterday", true, "bi-clock-history", KpiTone.Pending),
                ],
                SalesSeries:
                [
                    new("5k", 24m), new("10k", 32m), new("15k", 41m), new("20k", 58m),
                    new("25k", 46m), new("30k", 38m), new("35k", 52m), new("40k", 44m),
                    new("45k", 63m), new("50k", 56m), new("55k", 49m), new("60k", 61m),
                ],
                HighlightValue: "$58,412.40",
                Deals: DefaultDeals),

            "November" => new DashboardSnapshot(
                Month: "November",
                Kpis:
                [
                    new("Total User", "42,910", "9.1%", "Up from yesterday", true, "bi-people-fill", KpiTone.Users),
                    new("Total Order", "11,204", "3.4%", "Up from past week", true, "bi-box-fill", KpiTone.Orders),
                    new("Total Sales", "$96,480", "2.9%", "Up from yesterday", true, "bi-graph-up-arrow", KpiTone.Sales),
                    new("Total Pending", "1,892", "1.2%", "Down from yesterday", false, "bi-clock-history", KpiTone.Pending),
                ],
                SalesSeries:
                [
                    new("5k", 28m), new("10k", 39m), new("15k", 51m), new("20k", 76m),
                    new("25k", 54m), new("30k", 62m), new("35k", 48m), new("40k", 71m),
                    new("45k", 58m), new("50k", 66m), new("55k", 61m), new("60k", 74m),
                ],
                HighlightValue: "$71,840.25",
                Deals: DefaultDeals),

            "December" => new DashboardSnapshot(
                Month: "December",
                Kpis:
                [
                    new("Total User", "45,108", "10.8%", "Up from yesterday", true, "bi-people-fill", KpiTone.Users),
                    new("Total Order", "12,640", "5.2%", "Up from past week", true, "bi-box-fill", KpiTone.Orders),
                    new("Total Sales", "$112,300", "4.8%", "Up from yesterday", true, "bi-graph-up-arrow", KpiTone.Sales),
                    new("Total Pending", "1,640", "2.1%", "Down from yesterday", false, "bi-clock-history", KpiTone.Pending),
                ],
                SalesSeries:
                [
                    new("5k", 35m), new("10k", 44m), new("15k", 58m), new("20k", 89m),
                    new("25k", 68m), new("30k", 74m), new("35k", 61m), new("40k", 84m),
                    new("45k", 72m), new("50k", 79m), new("55k", 69m), new("60k", 86m),
                ],
                HighlightValue: "$84,920.00",
                Deals: DefaultDeals),

            _ => new DashboardSnapshot(
                Month: "October",
                Kpis:
                [
                    new("Total User", "40,689", "8.5%", "Up from yesterday", true, "bi-people-fill", KpiTone.Users),
                    new("Total Order", "10,293", "1.3%", "Up from past week", true, "bi-box-fill", KpiTone.Orders),
                    new("Total Sales", "$89,000", "4.3%", "Down from yesterday", false, "bi-graph-up-arrow", KpiTone.Sales),
                    new("Total Pending", "2,040", "1.8%", "Up from yesterday", true, "bi-clock-history", KpiTone.Pending),
                ],
                SalesSeries:
                [
                    new("5k", 20m), new("10k", 30m), new("15k", 48m), new("20k", 86m),
                    new("25k", 42m), new("30k", 55m), new("35k", 26m), new("40k", 52m),
                    new("45k", 68m), new("50k", 49m), new("55k", 64m), new("60k", 57m),
                ],
                HighlightValue: "$64,366.77",
                Deals: DefaultDeals),
        };

        return Task.FromResult(snapshot);
    }
}
