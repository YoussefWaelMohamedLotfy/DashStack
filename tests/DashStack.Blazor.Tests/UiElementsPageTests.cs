using Bunit;

using DashStack.Blazor.Features.UIElements.Charts;
using DashStack.Blazor.Features.UIElements.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class UiElementsPageTests
{
    [Test]
    public async Task LoadsAllChartSectionsOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IUiElementsService, MockUiElementsService>();

        var cut = context.Render<UiElementsPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("UI Elements");
        await Assert.That(cut.FindAll("section.ds-ui-section-card").Count).IsEqualTo(3);
        await Assert.That(cut.Markup).Contains("Bar Chart");
        await Assert.That(cut.Markup).Contains("Pie Chart");
        await Assert.That(cut.Markup).Contains("Donut Chart");
    }

    [Test]
    public async Task ChangingFilterShowsOnlySelectedSectionAndResetRestoresAll()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IUiElementsService, MockUiElementsService>();

        var cut = context.Render<UiElementsPage>();

        await cut.Find("select[aria-label='Filter chart type']").ChangeAsync(new() { Value = "Pie Chart" });

        await Assert.That(cut.FindAll("section.ds-ui-section-card").Count).IsEqualTo(1);
        await Assert.That(cut.Find("h2").TextContent).IsEqualTo("Pie Chart");

        await cut.Find("button[aria-label='Reset filter']").ClickAsync();

        await Assert.That(cut.FindAll("section.ds-ui-section-card").Count).IsEqualTo(3);
    }
}
