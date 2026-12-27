using Bunit;

using DashStack.Blazor.Features.Dashboard.Models;
using DashStack.Blazor.Features.Dashboard.Overview;

namespace DashStack.Blazor.Tests;

public sealed class DealsDetailsTableTests
{
    [Test]
    public async Task RendersDealRowsCurrencyAndStatusClasses()
    {
        await using BunitContext context = new();
        IReadOnlyList<DealRow> deals =
        [
            new("Apple Watch", "bi-smartwatch", "6096 Marjolaine Landing", "12.09.2026 - 12.53 PM", 423, 34295m, DealStatus.Delivered),
            new("MacBook Pro", "bi-laptop", "8421 Pinehurst Drive", "14.09.2026 - 03.18 PM", 18, 35982m, DealStatus.Pending),
            new("iPad Air", "bi-tablet", "3390 Oakridge Blvd", "21.09.2026 - 05.12 PM", 45, 26955m, DealStatus.Rejected),
        ];

        var cut = context.Render<DealsDetailsTable>(parameters => parameters
            .Add(p => p.Deals, deals)
            .Add(p => p.SelectedMonth, "October")
            .Add(p => p.Months, ["September", "October", "November"]));

        var rows = cut.FindAll("tbody tr");
        await Assert.That(rows.Count).IsEqualTo(3);
        await Assert.That(rows[0].TextContent).Contains("$34,295");
        await Assert.That(rows[0].QuerySelector(".ds-status-pill")?.ClassList).Contains("ds-status-delivered");
        await Assert.That(rows[1].QuerySelector(".ds-status-pill")?.ClassList).Contains("ds-status-pending");
        await Assert.That(rows[2].QuerySelector(".ds-status-pill")?.ClassList).Contains("ds-status-rejected");
    }

    [Test]
    public async Task InvokesOnMonthChangedWhenSelectionChanges()
    {
        await using BunitContext context = new();
        string? selected = null;

        var cut = context.Render<DealsDetailsTable>(parameters => parameters
            .Add(p => p.Deals, [])
            .Add(p => p.SelectedMonth, "October")
            .Add(p => p.Months, ["September", "October", "November"])
            .Add(p => p.OnMonthChanged, month => selected = month));

        await cut.Find("select").ChangeAsync(new() { Value = "November" });

        await Assert.That(selected).IsEqualTo("November");
    }
}
