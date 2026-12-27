using DashStack.Blazor.Features.Calendar.Models;

namespace DashStack.Blazor.Features.Calendar.Services;

public sealed class MockCalendarService : ICalendarService
{
    private readonly Lock _gate = new();
    private readonly List<CalendarEvent> _events;

    public MockCalendarService()
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Local);
        var nextMonth = monthStart.AddMonths(1);

        _events =
        [
            new(
                Id: "evt-design-conference",
                Title: "Design Conference",
                Initials: "DC",
                Start: monthStart.AddDays(1).AddHours(9).AddMinutes(30),
                End: monthStart.AddDays(3).AddHours(17),
                Location: "56 Davion Mission Suite 157, Meaghanberg",
                Description: "Annual product design conference covering design systems, prototyping workflows, and accessibility.",
                Color: CalendarEventColor.Purple,
                Attendees: ["AM", "SL", "JK", "DR"],
                ExtraAttendeeCount: 15),
            new(
                Id: "evt-weekend-festival",
                Title: "Weekend Festival",
                Initials: "WF",
                Start: monthStart.AddDays(6).AddHours(10),
                End: monthStart.AddDays(7).AddHours(20),
                Location: "853 Moore Flats Suite 158, Sweden",
                Description: "Company-sponsored team gathering with workshops, demos, and outdoor sessions.",
                Color: CalendarEventColor.Danger,
                Attendees: ["EC", "MT", "RP"],
                ExtraAttendeeCount: 20),
            new(
                Id: "evt-glastonbury-festival",
                Title: "Glastonbury Festival",
                Initials: "GF",
                Start: monthStart.AddDays(11).AddHours(12),
                End: monthStart.AddDays(13).AddHours(22),
                Location: "646 Walter Road Apt. 571, Turks and Caicos",
                Description: "Multi-day partner showcase and networking retreat.",
                Color: CalendarEventColor.Warning,
                Attendees: ["KL", "BN", "OW"],
                ExtraAttendeeCount: 14),
            new(
                Id: "evt-product-launch",
                Title: "Product Launch Sync",
                Initials: "PL",
                Start: monthStart.AddDays(15).AddHours(14),
                End: monthStart.AddDays(15).AddHours(15).AddMinutes(30),
                Location: "Conference Room 402 / Hybrid",
                Description: "Final launch readiness review across engineering, marketing, and customer support.",
                Color: CalendarEventColor.Primary,
                Attendees: ["JH", "TN", "AR"],
                ExtraAttendeeCount: 6),
            new(
                Id: "evt-engineering-review",
                Title: "Q4 Engineering Review",
                Initials: "ER",
                Start: monthStart.AddDays(19).AddHours(11),
                End: monthStart.AddDays(20).AddHours(13),
                Location: "HQ Auditorium",
                Description: "Architecture roadmap, performance benchmarks, and reliability goals for next quarter.",
                Color: CalendarEventColor.Success,
                Attendees: ["VS", "LM", "PK", "NC"],
                ExtraAttendeeCount: 10),
            new(
                Id: "evt-ux-workshop",
                Title: "UI/UX Workshop",
                Initials: "UW",
                Start: monthStart.AddDays(22).AddHours(15),
                End: monthStart.AddDays(22).AddHours(17),
                Location: "Design Lab B",
                Description: "Hands-on session aligning Blazor component tokens and dark-mode contrast standards.",
                Color: CalendarEventColor.Primary,
                Attendees: ["HF", "GD", "CB"],
                ExtraAttendeeCount: 5),
            new(
                Id: "evt-marketing-strategy",
                Title: "Marketing Strategy",
                Initials: "MS",
                Start: monthStart.AddDays(25).AddHours(10).AddMinutes(30),
                End: monthStart.AddDays(25).AddHours(12),
                Location: "912 Harbor View Ave",
                Description: "Campaign planning and channel budget review for the upcoming release cycle.",
                Color: CalendarEventColor.Purple,
                Attendees: ["EM", "JR", "TS"],
                ExtraAttendeeCount: 8),
            new(
                Id: "evt-annual-summit",
                Title: "Annual Summit Kickoff",
                Initials: "AS",
                Start: nextMonth.AddDays(1).AddHours(9),
                End: nextMonth.AddDays(1).AddHours(16),
                Location: "Grand Convention Hall",
                Description: "Opening keynote and breakout sessions with leadership and regional teams.",
                Color: CalendarEventColor.Warning,
                Attendees: ["RD", "AL", "MK", "SW"],
                ExtraAttendeeCount: 22),
        ];
    }

    public Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            IReadOnlyList<CalendarEvent> snapshot = [.. _events.OrderBy(e => e.Start)];
            return Task.FromResult(snapshot);
        }
    }

    public Task<CalendarEvent> AddEventAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(calendarEvent);
        cancellationToken.ThrowIfCancellationRequested();

        var created = string.IsNullOrWhiteSpace(calendarEvent.Id)
            ? calendarEvent with { Id = $"evt-{Guid.NewGuid():N}" }
            : calendarEvent;

        lock (_gate)
        {
            _events.Add(created);
        }

        return Task.FromResult(created);
    }

    public Task DeleteEventAsync(string eventId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventId);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _events.RemoveAll(e => string.Equals(e.Id, eventId, StringComparison.Ordinal));
        }

        return Task.CompletedTask;
    }
}
