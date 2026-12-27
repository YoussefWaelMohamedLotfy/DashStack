using DashStack.Blazor.Features.Calendar.Models;

namespace DashStack.Blazor.Features.Calendar.Services;

public interface ICalendarService
{
    Task<IReadOnlyList<CalendarEvent>> GetEventsAsync(CancellationToken cancellationToken = default);

    Task<CalendarEvent> AddEventAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken = default);

    Task DeleteEventAsync(string eventId, CancellationToken cancellationToken = default);
}
