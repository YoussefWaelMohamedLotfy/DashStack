using System.Globalization;

using Bunit;

using DashStack.Blazor.Features.Calendar.Overview;
using DashStack.Blazor.Features.Calendar.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class CalendarPageTests
{
    [Test]
    public async Task RendersSidebarAndMonthGridOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ICalendarService, MockCalendarService>();

        var cut = context.Render<CalendarPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Calendar");
        await Assert.That(cut.Markup).Contains("Add New Event");
        await Assert.That(cut.Markup).Contains("You are going to");
        await Assert.That(cut.FindAll(".ds-upcoming-item").Count).IsEqualTo(4);
        await Assert.That(cut.FindAll(".ds-weekday-cell").Count).IsEqualTo(7);
        await Assert.That(cut.Markup).Contains("Design Conference");
        await Assert.That(cut.Markup).Contains("See More");
    }

    [Test]
    public async Task SeeMoreTogglesAllUpcomingEvents()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ICalendarService, MockCalendarService>();

        var cut = context.Render<CalendarPage>();

        await cut.Find(".ds-see-more-btn").ClickAsync();
        await Assert.That(cut.FindAll(".ds-upcoming-item").Count).IsEqualTo(8);
        await Assert.That(cut.Find(".ds-see-more-btn").TextContent.Trim()).IsEqualTo("Show Less");

        await cut.Find(".ds-see-more-btn").ClickAsync();
        await Assert.That(cut.FindAll(".ds-upcoming-item").Count).IsEqualTo(4);
    }

    [Test]
    public async Task ClickingEventOpensAndClosesEventDetailsModal()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ICalendarService, MockCalendarService>();

        var cut = context.Render<CalendarPage>();

        await cut.Find(".ds-upcoming-card").ClickAsync();
        var dialog = cut.Find(".ds-details-modal");
        await Assert.That(dialog.GetAttribute("role")).IsEqualTo("dialog");
        await Assert.That(dialog.TextContent).Contains("Design Conference");
        await Assert.That(dialog.TextContent).Contains("56 Davion Mission Suite 157, Meaghanberg");

        await cut.Find("button[aria-label='Close event details']").ClickAsync();
        await Assert.That(cut.FindAll(".ds-details-modal").Count).IsEqualTo(0);
    }

    [Test]
    public async Task AddNewEventModalCreatesEventLive()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ICalendarService, MockCalendarService>();

        var cut = context.Render<CalendarPage>();

        await cut.Find(".ds-add-event-btn").ClickAsync();
        await Assert.That(cut.FindAll(".ds-add-modal").Count).IsEqualTo(1);

        await cut.Find("#ds-event-title-input").ChangeAsync(new() { Value = "Release Retrospective" });
        await cut.Find("#ds-location-input").ChangeAsync(new() { Value = "Zoom Room A" });
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.FindAll(".ds-add-modal").Count).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Release Retrospective");
    }

    [Test]
    public async Task ViewToggleSwitchesBetweenMonthWeekAndDay()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ICalendarService, MockCalendarService>();

        var cut = context.Render<CalendarPage>();

        var buttons = cut.FindAll(".ds-view-btn");
        await buttons[1].ClickAsync();
        await Assert.That(cut.FindAll(".ds-week-grid").Count).IsEqualTo(1);

        await buttons[0].ClickAsync();
        await Assert.That(cut.FindAll(".ds-day-view").Count).IsEqualTo(1);

        await buttons[2].ClickAsync();
        await Assert.That(cut.FindAll(".ds-month-grid").Count).IsEqualTo(1);
    }

    [Test]
    public async Task NavigationArrowsAndTodayButtonUpdatePeriodHeading()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ICalendarService, MockCalendarService>();

        var cut = context.Render<CalendarPage>();
        var currentHeading = DateTime.Today.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
        var nextHeading = DateTime.Today.AddMonths(1).ToString("MMMM yyyy", CultureInfo.CurrentCulture);

        await Assert.That(cut.Find(".ds-period-title").TextContent).IsEqualTo(currentHeading);

        await cut.Find("button[aria-label='Next month']").ClickAsync();
        await Assert.That(cut.Find(".ds-period-title").TextContent).IsEqualTo(nextHeading);

        await cut.Find(".ds-toolbar-btn").ClickAsync();
        await Assert.That(cut.Find(".ds-period-title").TextContent).IsEqualTo(currentHeading);
    }
}
