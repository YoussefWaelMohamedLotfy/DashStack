using System.Globalization;

using DashStack.Blazor.Features.UIElements.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.UIElements.Charts;

public partial class DonutChartCard
{
    private const double ViewSize = 148;
    private const double Center = 74;
    private const double Radius = 54;
    private const double StrokeWidth = 20;
    private const double Circumference = 2.0 * Math.PI * Radius;

    [Parameter, EditorRequired]
    public IReadOnlyList<DonutChartWidget> Charts { get; set; } = [];

    private static List<DonutArcGeometry> ComputeArcs(DonutChartWidget chart)
    {
        var result = new List<DonutArcGeometry>(chart.Slices.Count);
        var total = chart.Slices.Sum(s => Math.Max(0m, s.Value));
        if (total <= 0m)
        {
            return result;
        }

        var accumulatedLength = 0.0;

        foreach (var slice in chart.Slices)
        {
            var value = Math.Max(0m, slice.Value);
            if (value <= 0m)
            {
                continue;
            }

            var fraction = (double)(value / total);
            var arcLength = fraction * Circumference;
            var gapLength = Circumference - arcLength;
            var dashArray = string.Create(
                CultureInfo.InvariantCulture,
                $"{arcLength:0.##} {gapLength:0.##}");
            var dashOffset = (-accumulatedLength).ToString("0.##", CultureInfo.InvariantCulture);
            var percentText = $"{(fraction * 100.0).ToString("0", CultureInfo.InvariantCulture)}%";

            result.Add(new DonutArcGeometry(dashArray, dashOffset, slice.Label, percentText, slice.ColorToken));
            accumulatedLength += arcLength;
        }

        return result;
    }

    private sealed record DonutArcGeometry(
        string DashArray,
        string DashOffset,
        string Label,
        string PercentText,
        string ColorToken);
}
