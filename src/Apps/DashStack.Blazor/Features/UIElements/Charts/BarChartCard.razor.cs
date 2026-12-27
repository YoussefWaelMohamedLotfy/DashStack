using System.Globalization;

using DashStack.Blazor.Features.UIElements.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.UIElements.Charts;

public partial class BarChartCard
{
    private const double ViewWidth = 240;
    private const double ViewHeight = 148;
    private const double PadLeft = 10;
    private const double PadRight = 10;
    private const double PadTop = 10;
    private const double PadBottom = 22;

    [Parameter, EditorRequired]
    public IReadOnlyList<BarChartWidget> Charts { get; set; } = [];

    private static IReadOnlyList<string> GridLines { get; } = BuildGridLines();

    private static List<BarGeometry> ComputeBars(BarChartWidget chart)
    {
        var result = new List<BarGeometry>(chart.Bars.Count);
        if (chart.Bars.Count == 0)
        {
            return result;
        }

        var plotWidth = ViewWidth - PadLeft - PadRight;
        var plotHeight = ViewHeight - PadTop - PadBottom;
        var maxVal = chart.MaxValue > 0m ? chart.MaxValue : chart.Bars.Max(b => b.Value);
        if (maxVal <= 0m)
        {
            maxVal = 1m;
        }

        var slotWidth = plotWidth / chart.Bars.Count;
        var barWidth = Math.Clamp(slotWidth * 0.54, 10, 24);
        var baseline = PadTop + plotHeight;

        for (var i = 0; i < chart.Bars.Count; i++)
        {
            var segment = chart.Bars[i];
            var clamped = Math.Clamp(segment.Value, 0m, maxVal);
            var height = (double)(clamped / maxVal) * plotHeight;
            var x = PadLeft + (i * slotWidth) + ((slotWidth - barWidth) / 2.0);
            var y = baseline - height;
            var labelX = x + (barWidth / 2.0);

            result.Add(new BarGeometry(
                Fmt(x),
                Fmt(y),
                Fmt(barWidth),
                Fmt(height),
                Fmt(labelX),
                segment.Label,
                segment.Value.ToString("0", CultureInfo.InvariantCulture),
                segment.ColorToken));
        }

        return result;
    }

    private static List<string> BuildGridLines()
    {
        var plotHeight = ViewHeight - PadTop - PadBottom;
        double[] fractions = [0.0, 0.33, 0.66, 1.0];
        return fractions
            .Select(f => Fmt(PadTop + (f * plotHeight)))
            .ToList();
    }

    private static string Fmt(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private sealed record BarGeometry(
        string X,
        string Y,
        string Width,
        string Height,
        string LabelX,
        string Label,
        string DisplayValue,
        string ColorToken);
}
