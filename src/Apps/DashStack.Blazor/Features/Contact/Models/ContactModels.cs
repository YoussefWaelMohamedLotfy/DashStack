using System.ComponentModel.DataAnnotations;

namespace DashStack.Blazor.Features.Contact.Models;

public enum ContactGender
{
    Male,
    Female,
    NonBinary,
    PreferNotToSay,
}

public enum ContactAccentTone
{
    Blue,
    Purple,
    Teal,
    Amber,
    Rose,
    Indigo,
}

public sealed record ContactItem(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly? DateOfBirth,
    ContactGender Gender,
    ContactAccentTone AccentTone)
{
    public string FullName => $"{FirstName} {LastName}".Trim();

    public string Initials
    {
        get
        {
            char? first = string.IsNullOrWhiteSpace(FirstName) ? null : char.ToUpperInvariant(FirstName.Trim()[0]);
            char? last = string.IsNullOrWhiteSpace(LastName) ? null : char.ToUpperInvariant(LastName.Trim()[0]);

            return (first, last) switch
            {
                (char f, char l) => string.Concat(f, l),
                (char f, null) => f.ToString(),
                (null, char l) => l.ToString(),
                _ => "?",
            };
        }
    }
}

public sealed class NewContactInput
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
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [StringLength(30, ErrorMessage = "Phone number must be 30 characters or fewer.")]
    public string PhoneNumber { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    public ContactGender Gender { get; set; } = ContactGender.Male;
}
