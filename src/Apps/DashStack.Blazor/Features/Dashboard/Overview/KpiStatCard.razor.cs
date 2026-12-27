using DashStack.Blazor.Features.Dashboard.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Dashboard.Overview;

public partial class KpiStatCard
{
    [Parameter, EditorRequired]
    public KpiStat Stat { get; set; } = default!;

    private string ToneCssClass => Stat.Tone switch
    {
        KpiTone.Users => "ds-kpi-users",
        KpiTone.Orders => "ds-kpi-orders",
        KpiTone.Sales => "ds-kpi-sales",
        KpiTone.Pending => "ds-kpi-pending",
        _ => "ds-kpi-users",
    };
}
