using DashStack.Blazor.Features.Calendar.Models;
using DashStack.Blazor.Features.Calendar.Services;

namespace DashStack.Blazor.Tests;

public sealed class MockCalendarServiceTests
{
    [Test]
    public async Task GetEventsAsyncReturnsSeededEventsOrderedByStart()
    {
        MockCalendarService service = new();

        var events = await service.GetEventsAsync();

        await Assert.That(events.Count).IsEqualTo(8);
        await Assert.That(events[0].Title).IsEqualTo("Design Conference");
        for (var i = 1; i < events.Count; i++)
        {
            await Assert.That(events[i].Start >= events[i - 1].Start).IsTrue();
        }
    }

    [Test]
    public async Task AddEventAsyncAssignsIdAndPersistsEvent()
    {
        MockCalendarService service = new();
        var start = DateTime.Today.AddHours(13);
        CalendarEvent newEvent = new(
            Id: string.Empty,
            Title: "Sprint Demo",
            Initials: "SD",
            Start: start,
            End: start.AddHours(1),
            Location: "Room 201",
            Description: "Demo new features.",
            Color: CalendarEventColor.Primary,
            Attendees: ["AB", "CD"]);

        var created = await service.AddEventAsync(newEvent);
        var allEvents = await service.GetEventsAsync();

        await Assert.That(created.Id).IsNotEmpty();
        await Assert.That(allEvents.Count).IsEqualTo(9);
        await Assert.That(allEvents.Any(e => e.Id == created.Id && e.Title == "Sprint Demo")).IsTrue();
    }

    [Test]
    public async Task DeleteEventAsyncRemovesMatchingEvent()
    {
        MockCalendarService service = new();
        var initial = await service.GetEventsAsync();
        var targetId = initial[0].Id;

        await service.DeleteEventAsync(targetId);
        var updated = await service.GetEventsAsync();

        await Assert.That(updated.Count).IsEqualTo(initial.Count - 1);
        await Assert.That(updated.Any(e => e.Id == targetId)).IsFalse();
    }

    [Test]
    public async Task GetEventsAsyncHonorsCancelledToken()
    {
        MockCalendarService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetEventsAsync(cts.Token))
            .Throws<OperationCanceledException>();
    }
}
