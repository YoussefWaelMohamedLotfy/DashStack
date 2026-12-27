using System.ComponentModel.DataAnnotations;

namespace DashStack.Blazor.Features.Calendar.Models;

public enum ScheduleViewMode
{
    Day,
    Week,
    Month,
}

public enum CalendarEventColor
{
    Primary,
    Purple,
    Warning,
    Danger,
    Success,
}

public sealed record CalendarEvent(
    string Id,
    string Title,
    string Initials,
    DateTime Start,
    DateTime End,
    string Location,
    string Description,
    CalendarEventColor Color,
    IReadOnlyList<string> Attendees,
    int ExtraAttendeeCount = 0);

public sealed class NewCalendarEventFormModel
{
    [Required(ErrorMessage = "Event title is required.")]
    [StringLength(80, ErrorMessage = "Event title must be 80 characters or fewer.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Start date is required.")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "End date is required.")]
    public DateTime EndDate { get; set; } = DateTime.Today;

    public TimeOnly EndTime { get; set; } = new(10, 0);

    [StringLength(120, ErrorMessage = "Location must be 120 characters or fewer.")]
    public string Location { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description must be 500 characters or fewer.")]
    public string Description { get; set; } = string.Empty;

    public CalendarEventColor Color { get; set; } = CalendarEventColor.Primary;

    [StringLength(240, ErrorMessage = "Attendees list must be 240 characters or fewer.")]
    public string AttendeesText { get; set; } = string.Empty;
}
