using System.Globalization;
using System.Net;
using DashStack.Blazor.Features.Dashboard.Models;
using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Dashboard.Overview;

public partial class SalesDetailsChart
{
    private const double ViewWidth = 1040;
    private const double ViewHeight = 290;
    private const double PadLeft = 52;
    private const double PadRight = 24;
    private const double PadTop = 38;
    private const double PadBottom = 34;

    [Parameter, EditorRequired]
    public IReadOnlyList<SalesPoint> Series { get; set; } = [];

    [Parameter, EditorRequired]
    public string HighlightValue { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string SelectedMonth { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public IReadOnlyList<string> Months { get; set; } = [];

    [Parameter]
    public EventCallback<string> OnMonthChanged { get; set; }

    private IReadOnlyList<AxisTick> YAxisTicks { get; } = BuildYAxisTicks();
    private List<PlotPoint> PlotPoints { get; set; } = [];
    private string LinePath { get; set; } = string.Empty;
    private string AreaPath { get; set; } = string.Empty;
    private int PeakIndex { get; set; }
    private PlotPoint? PeakPoint { get; set; }
    private string TooltipX { get; set; } = "0";
    private string TooltipY { get; set; } = "0";

    protected override void OnParametersSet()
    {
        BuildPaths();
    }

    private async Task HandleMonthChangedAsync(ChangeEventArgs e)
    {
        var value = e.Value?.ToString();
        if (!string.IsNullOrWhiteSpace(value))
        {
            await OnMonthChanged.InvokeAsync(value);
        }
    }

    private void BuildPaths()
    {
        PlotPoints.Clear();
        LinePath = string.Empty;
        AreaPath = string.Empty;
        PeakPoint = null;
        PeakIndex = 0;

        if (Series.Count == 0)
        {
            return;
        }

        var plotWidth = ViewWidth - PadLeft - PadRight;
        var plotHeight = ViewHeight - PadTop - PadBottom;
        var maxVal = 100m;
        var peakVal = decimal.MinValue;

        for (var i = 0; i < Series.Count; i++)
        {
            var ratio = Series.Count == 1 ? 0.5 : (double)i / (Series.Count - 1);
            var x = PadLeft + (ratio * plotWidth);
            var yRatio = (double)Math.Clamp(Series[i].Value, 0m, maxVal) / (double)maxVal;
            var y = PadTop + ((1.0 - yRatio) * plotHeight);
            PlotPoints.Add(new PlotPoint(
                Fmt(x),
                Fmt(y),
                x,
                y,
                Series[i].Label,
                Series[i].Value.ToString("0", CultureInfo.InvariantCulture)));

            if (Series[i].Value > peakVal)
            {
                peakVal = Series[i].Value;
                PeakIndex = i;
            }
        }

        PeakPoint = PlotPoints[PeakIndex];
        TooltipX = Fmt(Math.Clamp(PeakPoint.XValue, PadLeft + 48, ViewWidth - PadRight - 48));
        TooltipY = Fmt(Math.Max(PadTop, PeakPoint.YValue - 10));

        LinePath = string.Join(
            " ",
            PlotPoints.Select((p, idx) => $"{(idx == 0 ? "M" : "L")} {p.X} {p.Y}"));

        var baseline = Fmt(PadTop + plotHeight);
        AreaPath = $"{LinePath} L {PlotPoints[^1].X} {baseline} L {PlotPoints[0].X} {baseline} Z";
    }

    private static List<AxisTick> BuildYAxisTicks()
    {
        var plotHeight = ViewHeight - PadTop - PadBottom;
        int[] values = [20, 40, 60, 80, 100];
        return values
            .Select(v =>
            {
                var y = PadTop + ((1.0 - (v / 100.0)) * plotHeight);
                return new AxisTick($"{v}%", Fmt(y), y);
            })
            .ToList();
    }

    private static MarkupString RenderSvgText(double x, double y, string textAnchor, string cssClass, string content) =>
        new($"<text x=\"{Fmt(x)}\" y=\"{Fmt(y)}\" text-anchor=\"{textAnchor}\" class=\"{cssClass}\">{WebUtility.HtmlEncode(content)}</text>");

    private static MarkupString RenderTooltipText(string content) =>
        new($"<text x=\"0\" y=\"-13\" text-anchor=\"middle\" fill=\"#FFFFFF\" font-size=\"11\" font-weight=\"700\">{WebUtility.HtmlEncode(content)}</text>");

    private static string Fmt(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private sealed record AxisTick(string Label, string Y, double YValue);

    private sealed record PlotPoint(
        string X,
        string Y,
        double XValue,
        double YValue,
        string Label,
        string Value);
}
