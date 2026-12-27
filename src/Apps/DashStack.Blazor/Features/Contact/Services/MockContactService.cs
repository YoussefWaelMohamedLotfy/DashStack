using DashStack.Blazor.Features.Contact.Models;

namespace DashStack.Blazor.Features.Contact.Services;

public sealed class MockContactService : IContactService
{
    private static readonly ContactAccentTone[] AccentCycle =
    [
        ContactAccentTone.Blue,
        ContactAccentTone.Purple,
        ContactAccentTone.Teal,
        ContactAccentTone.Rose,
        ContactAccentTone.Amber,
        ContactAccentTone.Indigo,
    ];

    private readonly List<ContactItem> _contacts =
    [
        new(
            Guid.Parse("b5f8b3c1-72a0-4e43-8a6b-1f1e3d2b1001"),
            "Jason",
            "Price",
            "kuhlman.jermey@yahoo.com",
            "+1 (555) 234-8910",
            new DateOnly(1990, 4, 12),
            ContactGender.Male,
            ContactAccentTone.Blue),
        new(
            Guid.Parse("b5f8b3c1-72a0-4e43-8a6b-1f1e3d2b1002"),
            "Duane",
            "Dean",
            "rusty.botsford@wilfrid.io",
            "+1 (555) 482-1934",
            new DateOnly(1988, 9, 25),
            ContactGender.Male,
            ContactAccentTone.Purple),
        new(
            Guid.Parse("b5f8b3c1-72a0-4e43-8a6b-1f1e3d2b1003"),
            "Jonathan",
            "Barker",
            "cora_haley@quinn.biz",
            "+1 (555) 619-4402",
            new DateOnly(1992, 1, 8),
            ContactGender.Male,
            ContactAccentTone.Teal),
        new(
            Guid.Parse("b5f8b3c1-72a0-4e43-8a6b-1f1e3d2b1004"),
            "Rosie",
            "Glover",
            "lockman.marques@hotmail.com",
            "+1 (555) 703-5521",
            new DateOnly(1994, 6, 19),
            ContactGender.Female,
            ContactAccentTone.Rose),
        new(
            Guid.Parse("b5f8b3c1-72a0-4e43-8a6b-1f1e3d2b1005"),
            "Patrick",
            "Greer",
            "pearlie.eichmann@trevion.net",
            "+1 (555) 841-2290",
            new DateOnly(1986, 11, 3),
            ContactGender.Male,
            ContactAccentTone.Amber),
        new(
            Guid.Parse("b5f8b3c1-72a0-4e43-8a6b-1f1e3d2b1006"),
            "Darrell",
            "Ortega",
            "chaya.shields@ferry.info",
            "+1 (555) 950-7183",
            new DateOnly(1991, 7, 30),
            ContactGender.Male,
            ContactAccentTone.Indigo),
    ];

    public Task<IReadOnlyList<ContactItem>> GetContactsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<ContactItem> snapshot = [.. _contacts];
        return Task.FromResult(snapshot);
    }

    public Task<ContactItem> AddContactAsync(NewContactInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();

        var tone = AccentCycle[_contacts.Count % AccentCycle.Length];
        var created = new ContactItem(
            Id: Guid.NewGuid(),
            FirstName: input.FirstName.Trim(),
            LastName: input.LastName.Trim(),
            Email: input.Email.Trim(),
            PhoneNumber: input.PhoneNumber.Trim(),
            DateOfBirth: input.DateOfBirth,
            Gender: input.Gender,
            AccentTone: tone);

        _contacts.Add(created);
        return Task.FromResult(created);
    }
}
