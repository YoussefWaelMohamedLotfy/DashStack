using System.Globalization;

using DashStack.Blazor.Features.UIElements.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.UIElements.Charts;

public partial class PieChartCard
{
    private const double ViewSize = 148;
    private const double Center = 74;
    private const double Radius = 64;

    [Parameter, EditorRequired]
    public IReadOnlyList<PieChartWidget> Charts { get; set; } = [];

    private static List<PieSliceGeometry> ComputeSlices(PieChartWidget chart)
    {
        var result = new List<PieSliceGeometry>(chart.Slices.Count);
        var total = chart.Slices.Sum(s => Math.Max(0m, s.Value));
        if (total <= 0m)
        {
            return result;
        }

        var currentAngle = -Math.PI / 2.0;

        foreach (var slice in chart.Slices)
        {
            var value = Math.Max(0m, slice.Value);
            if (value <= 0m)
            {
                continue;
            }

            var fraction = (double)(value / total);
            var sweep = fraction * Math.PI * 2.0;
            var endAngle = currentAngle + sweep;

            var x1 = Center + (Radius * Math.Cos(currentAngle));
            var y1 = Center + (Radius * Math.Sin(currentAngle));
            var x2 = Center + (Radius * Math.Cos(endAngle));
            var y2 = Center + (Radius * Math.Sin(endAngle));
            var largeArc = sweep > Math.PI ? 1 : 0;

            var path = string.Create(
                CultureInfo.InvariantCulture,
                $"M {Center:0.##} {Center:0.##} L {x1:0.##} {y1:0.##} A {Radius:0.##} {Radius:0.##} 0 {largeArc} 1 {x2:0.##} {y2:0.##} Z");

            var percentText = $"{(fraction * 100.0).ToString("0", CultureInfo.InvariantCulture)}%";
            result.Add(new PieSliceGeometry(path, slice.Label, percentText, slice.ColorToken));

            currentAngle = endAngle;
        }

        return result;
    }

    private sealed record PieSliceGeometry(
        string Path,
        string Label,
        string PercentText,
        string ColorToken);
}
