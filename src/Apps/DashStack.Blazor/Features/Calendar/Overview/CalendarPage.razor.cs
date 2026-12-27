using System.Globalization;

using DashStack.Blazor.Features.Calendar.Models;
using DashStack.Blazor.Features.Calendar.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DashStack.Blazor.Features.Calendar.Overview;

public partial class CalendarPage : IDisposable
{
    private const int InitialUpcomingCount = 4;

    private static readonly string[] WeekdayLabels = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];

    private static readonly CalendarEventColor[] AvailableColors =
    [
        CalendarEventColor.Primary,
        CalendarEventColor.Purple,
        CalendarEventColor.Warning,
        CalendarEventColor.Danger,
        CalendarEventColor.Success,
    ];

    private CancellationTokenSource? _loadCts;

    [Inject]
    private ICalendarService CalendarService { get; set; } = default!;

    private bool IsLoading { get; set; } = true;
    private IReadOnlyList<CalendarEvent> Events { get; set; } = [];
    private DateTime CurrentDate { get; set; } = DateTime.Today;
    private ScheduleViewMode ActiveView { get; set; } = ScheduleViewMode.Month;
    private bool ShowAllUpcoming { get; set; }
    private CalendarEvent? SelectedEvent { get; set; }
    private bool IsAddModalOpen { get; set; }
    private NewCalendarEventFormModel NewEventForm { get; set; } = new();
    private string? FormErrorMessage { get; set; }

    private string PeriodHeading => ActiveView switch
    {
        ScheduleViewMode.Day => CurrentDate.ToString("MMMM d, yyyy", CultureInfo.CurrentCulture),
        ScheduleViewMode.Week => FormatWeekHeading(CurrentDate),
        _ => CurrentDate.ToString("MMMM yyyy", CultureInfo.CurrentCulture),
    };

    private List<IReadOnlyList<CalendarDayCell>> MonthWeeks => BuildMonthWeeks(CurrentDate);

    private IReadOnlyList<DateTime> WeekDays => BuildWeekDays(CurrentDate);

    private IReadOnlyList<CalendarEvent> GetVisibleUpcomingEvents() =>
        ShowAllUpcoming ? Events : [.. Events.Take(InitialUpcomingCount)];

    protected override async Task OnInitializedAsync() => await LoadEventsAsync();

    private async Task LoadEventsAsync()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var events = await CalendarService.GetEventsAsync(token);
            if (!token.IsCancellationRequested)
            {
                Events = events;
                IsLoading = false;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer load or component disposal.
        }
    }

    private void GoToToday() => CurrentDate = DateTime.Today;

    private void NavigatePrevious() => CurrentDate = ActiveView switch
    {
        ScheduleViewMode.Day => CurrentDate.AddDays(-1),
        ScheduleViewMode.Week => CurrentDate.AddDays(-7),
        _ => CurrentDate.AddMonths(-1),
    };

    private void NavigateNext() => CurrentDate = ActiveView switch
    {
        ScheduleViewMode.Day => CurrentDate.AddDays(1),
        ScheduleViewMode.Week => CurrentDate.AddDays(7),
        _ => CurrentDate.AddMonths(1),
    };

    private void SetView(ScheduleViewMode mode) => ActiveView = mode;

    private void ToggleShowAllUpcoming() => ShowAllUpcoming = !ShowAllUpcoming;

    private void SelectEvent(CalendarEvent calendarEvent)
    {
        SelectedEvent = calendarEvent;
        IsAddModalOpen = false;
    }

    private void CloseDetailsModal() => SelectedEvent = null;

    private void OpenAddModal() => OpenAddModalForDate(CurrentDate);

    private void OpenAddModalForDate(DateTime date)
    {
        SelectedEvent = null;
        FormErrorMessage = null;
        NewEventForm = new()
        {
            StartDate = date.Date,
            StartTime = new TimeOnly(9, 0),
            EndDate = date.Date,
            EndTime = new TimeOnly(10, 0),
            Color = CalendarEventColor.Primary,
        };
        IsAddModalOpen = true;
    }

    private void CloseAddModal()
    {
        IsAddModalOpen = false;
        FormErrorMessage = null;
    }

    private void HandleModalKeyDown(KeyboardEventArgs args)
    {
        if (!string.Equals(args.Key, "Escape", StringComparison.Ordinal))
        {
            return;
        }

        SelectedEvent = null;
        IsAddModalOpen = false;
        FormErrorMessage = null;
    }

    private void OnStartTimeChanged(ChangeEventArgs args)
    {
        if (TimeOnly.TryParseExact(args.Value?.ToString(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            NewEventForm.StartTime = parsed;
        }
    }

    private void OnEndTimeChanged(ChangeEventArgs args)
    {
        if (TimeOnly.TryParseExact(args.Value?.ToString(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            NewEventForm.EndTime = parsed;
        }
    }

    private async Task CreateEventAsync()
    {
        var start = NewEventForm.StartDate.Date.Add(NewEventForm.StartTime.ToTimeSpan());
        var end = NewEventForm.EndDate.Date.Add(NewEventForm.EndTime.ToTimeSpan());

        if (end < start)
        {
            FormErrorMessage = "End date and time must be on or after the start date and time.";
            return;
        }

        var attendees = ParseAttendeeInitials(NewEventForm.AttendeesText);
        var title = NewEventForm.Title.Trim();

        CalendarEvent created = new(
            Id: string.Empty,
            Title: title,
            Initials: BuildInitials(title),
            Start: start,
            End: end,
            Location: NewEventForm.Location.Trim(),
            Description: NewEventForm.Description.Trim(),
            Color: NewEventForm.Color,
            Attendees: attendees.Count > 0 ? attendees : ["ME"]);

        var token = _loadCts?.Token ?? CancellationToken.None;
        await CalendarService.AddEventAsync(created, token);
        await LoadEventsAsync();
        CurrentDate = start.Date;
        CloseAddModal();
    }

    private async Task DeleteSelectedEventAsync(string eventId)
    {
        var token = _loadCts?.Token ?? CancellationToken.None;
        await CalendarService.DeleteEventAsync(eventId, token);
        SelectedEvent = null;
        await LoadEventsAsync();
    }

    private string GetPreviousAriaLabel() => ActiveView switch
    {
        ScheduleViewMode.Day => "Previous day",
        ScheduleViewMode.Week => "Previous week",
        _ => "Previous month",
    };

    private string GetNextAriaLabel() => ActiveView switch
    {
        ScheduleViewMode.Day => "Next day",
        ScheduleViewMode.Week => "Next week",
        _ => "Next month",
    };

    private IReadOnlyList<CalendarEvent> GetEventsForDate(DateTime date)
    {
        var day = date.Date;
        return [.. Events
            .Where(e => e.Start.Date <= day && e.End.Date >= day)
            .OrderBy(e => e.Start)];
    }

    private List<IReadOnlyList<CalendarDayCell>> BuildMonthWeeks(DateTime anchor)
    {
        var firstOfMonth = new DateTime(anchor.Year, anchor.Month, 1, 0, 0, 0, DateTimeKind.Local);
        var startOffset = (int)firstOfMonth.DayOfWeek;
        var gridStart = firstOfMonth.AddDays(-startOffset);
        var daysInMonth = DateTime.DaysInMonth(anchor.Year, anchor.Month);
        var weekCount = (int)Math.Ceiling((startOffset + daysInMonth) / 7.0);
        var today = DateTime.Today;

        List<IReadOnlyList<CalendarDayCell>> weeks = [];

        for (var w = 0; w < weekCount; w++)
        {
            List<CalendarDayCell> row = [];
            for (var d = 0; d < 7; d++)
            {
                var date = gridStart.AddDays((w * 7) + d);
                var dayEvents = GetEventsForDate(date)
                    .Select(ev => CreateCellEvent(ev, date, d == 0))
                    .ToList();

                row.Add(new CalendarDayCell(
                    Date: date,
                    IsCurrentMonth: date.Month == anchor.Month && date.Year == anchor.Year,
                    IsToday: date.Date == today,
                    Events: dayEvents));
            }

            weeks.Add(row);
        }

        return weeks;
    }

    private static CellEventItem CreateCellEvent(CalendarEvent ev, DateTime date, bool isStartOfWeek)
    {
        var isStart = ev.Start.Date == date.Date;
        var isEnd = ev.End.Date == date.Date;

        var span = (isStart, isEnd) switch
        {
            (true, true) => EventSpanKind.Single,
            (true, false) => EventSpanKind.Start,
            (false, true) => EventSpanKind.End,
            _ => EventSpanKind.Middle,
        };

        return new CellEventItem(ev, span, ShowTitle: isStart || isStartOfWeek);
    }

    private static IReadOnlyList<DateTime> BuildWeekDays(DateTime anchor)
    {
        var start = anchor.Date.AddDays(-(int)anchor.DayOfWeek);
        return [.. Enumerable.Range(0, 7).Select(offset => start.AddDays(offset))];
    }

    private static string FormatWeekHeading(DateTime anchor)
    {
        var start = anchor.Date.AddDays(-(int)anchor.DayOfWeek);
        var end = start.AddDays(6);

        return start.Month == end.Month
            ? $"{start.ToString("MMM d", CultureInfo.CurrentCulture)} – {end.ToString("d, yyyy", CultureInfo.CurrentCulture)}"
            : $"{start.ToString("MMM d", CultureInfo.CurrentCulture)} – {end.ToString("MMM d, yyyy", CultureInfo.CurrentCulture)}";
    }

    private static string FormatEventShortDate(CalendarEvent ev)
    {
        var startText = ev.Start.ToString("MMM d, yyyy", CultureInfo.CurrentCulture);
        var timeText = ev.Start.ToString("h:mm tt", CultureInfo.CurrentCulture);
        return ev.Start.Date == DateTime.Today
            ? $"Today {timeText}"
            : $"{startText} at {timeText}";
    }

    private static string FormatEventFullDate(CalendarEvent ev) =>
        ev.Start.Date == ev.End.Date
            ? ev.Start.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture)
            : $"{ev.Start.ToString("MMM d", CultureInfo.CurrentCulture)} – {ev.End.ToString("MMM d, yyyy", CultureInfo.CurrentCulture)}";

    private static string FormatTimeRange(CalendarEvent ev) =>
        $"{ev.Start.ToString("h:mm tt", CultureInfo.CurrentCulture)} – {ev.End.ToString("h:mm tt", CultureInfo.CurrentCulture)}";

    private static string FormatCellAriaLabel(DateTime date) =>
        date.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture);

    private static string GetAttendeeSummary(CalendarEvent ev)
    {
        var total = ev.Attendees.Count + ev.ExtraAttendeeCount;
        return total == 1 ? "1 attendee" : $"{total} attendees";
    }

    private static int GetOverflowAttendeeCount(CalendarEvent ev, int shownMax) =>
        Math.Max(0, ev.Attendees.Count - shownMax) + ev.ExtraAttendeeCount;

    private static string GetColorClass(CalendarEventColor color) => color switch
    {
        CalendarEventColor.Purple => "ds-ev-purple",
        CalendarEventColor.Warning => "ds-ev-warning",
        CalendarEventColor.Danger => "ds-ev-danger",
        CalendarEventColor.Success => "ds-ev-success",
        _ => "ds-ev-primary",
    };

    private static string GetSpanClass(EventSpanKind span) => span switch
    {
        EventSpanKind.Start => "ds-pill-start",
        EventSpanKind.Middle => "ds-pill-middle",
        EventSpanKind.End => "ds-pill-end",
        _ => "ds-pill-single",
    };

    private static string BuildInitials(string title)
    {
        var words = title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return "EV";
        }

        if (words.Length == 1)
        {
            var word = words[0];
            return word.Length >= 2
                ? word[..2].ToUpperInvariant()
                : word.ToUpperInvariant();
        }

        return $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}";
    }

    private static List<string> ParseAttendeeInitials(string raw) =>
        [.. raw
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(BuildInitials)];

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        var cts = Interlocked.Exchange(ref _loadCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }

    private enum EventSpanKind
    {
        Single,
        Start,
        Middle,
        End,
    }

    private sealed record CellEventItem(CalendarEvent Event, EventSpanKind Span, bool ShowTitle);

    private sealed record CalendarDayCell(
        DateTime Date,
        bool IsCurrentMonth,
        bool IsToday,
        IReadOnlyList<CellEventItem> Events);
}
