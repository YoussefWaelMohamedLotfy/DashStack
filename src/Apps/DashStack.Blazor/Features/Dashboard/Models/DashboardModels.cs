namespace DashStack.Blazor.Features.Dashboard.Models;

public enum DealStatus
{
    Delivered,
    Pending,
    Rejected,
}

public enum KpiTone
{
    Users,
    Orders,
    Sales,
    Pending,
}

public sealed record KpiStat(
    string Title,
    string Value,
    string ChangePercent,
    string ChangeLabel,
    bool IsPositive,
    string IconClass,
    KpiTone Tone);

public sealed record SalesPoint(
    string Label,
    decimal Value);

public sealed record DealRow(
    string ProductName,
    string ProductIconClass,
    string Location,
    string DateTimeText,
    int Pieces,
    decimal Amount,
    DealStatus Status);

public sealed record DashboardSnapshot(
    string Month,
    IReadOnlyList<KpiStat> Kpis,
    IReadOnlyList<SalesPoint> SalesSeries,
    string HighlightValue,
    IReadOnlyList<DealRow> Deals);
