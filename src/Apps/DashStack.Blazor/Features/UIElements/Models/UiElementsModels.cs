namespace DashStack.Blazor.Features.UIElements.Models;

public sealed record ChartSegment(
    string Label,
    decimal Value,
    string ColorToken);

public sealed record BarChartWidget(
    string Title,
    string Subtitle,
    IReadOnlyList<ChartSegment> Bars,
    decimal MaxValue);

public sealed record PieChartWidget(
    string Title,
    string Subtitle,
    IReadOnlyList<ChartSegment> Slices);

public sealed record DonutChartWidget(
    string Title,
    string CenterValue,
    string CenterLabel,
    IReadOnlyList<ChartSegment> Slices);

public sealed record UiElementsSnapshot(
    string Filter,
    IReadOnlyList<BarChartWidget> BarCharts,
    IReadOnlyList<PieChartWidget> PieCharts,
    IReadOnlyList<DonutChartWidget> DonutCharts);
