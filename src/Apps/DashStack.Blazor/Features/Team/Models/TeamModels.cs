using System.ComponentModel.DataAnnotations;

namespace DashStack.Blazor.Features.Team.Models;

public sealed record TeamMember(
    Guid Id,
    string FirstName,
    string LastName,
    string Role,
    string Email,
    string PhoneNumber,
    string Gender)
{
    public string FullName => $"{FirstName} {LastName}".Trim();

    public string Initials
    {
        get
        {
            char? first = FirstName.Trim().Length > 0 ? char.ToUpperInvariant(FirstName.Trim()[0]) : null;
            char? last = LastName.Trim().Length > 0 ? char.ToUpperInvariant(LastName.Trim()[0]) : null;

            return (first, last) switch
            {
                (not null, not null) => $"{first}{last}",
                (not null, null) => $"{first}",
                (null, not null) => $"{last}",
                _ => "?",
            };
        }
    }
}

public sealed class AddTeamMemberRequest
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(60, ErrorMessage = "First name must be 60 characters or fewer.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(60, ErrorMessage = "Last name must be 60 characters or fewer.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(120, ErrorMessage = "Email address must be 120 characters or fewer.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [StringLength(32, ErrorMessage = "Phone number must be 32 characters or fewer.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Position is required.")]
    public string Position { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gender is required.")]
    public string Gender { get; set; } = string.Empty;
}
