using DashStack.Blazor.Features.Contact.Models;
using DashStack.Blazor.Features.Contact.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockContactServiceTests
{
    [Test]
    public async Task GetContactsAsyncReturnsExpectedFigmaContacts()
    {
        MockContactService service = new();

        IReadOnlyList<ContactItem> contacts = await service.GetContactsAsync();

        await Assert.That(contacts.Select(static c => c.FullName)).IsEquivalentTo(
            ["Jason Price", "Duane Dean", "Jonathan Barker", "Rosie Glover", "Patrick Greer", "Darrell Ortega"],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task AddContactAsyncAppendsTrimmedContactWithInitials()
    {
        MockContactService service = new();
        NewContactInput input = new()
        {
            FirstName = "  Nora  ",
            LastName = "  Lin  ",
            Email = "  nora.lin@example.com  ",
            PhoneNumber = "  +1 (555) 111-2222  ",
            DateOfBirth = new DateOnly(1995, 3, 14),
            Gender = ContactGender.Female,
        };

        ContactItem created = await service.AddContactAsync(input);
        IReadOnlyList<ContactItem> all = await service.GetContactsAsync();

        await Assert.That(created.Id).IsNotEqualTo(Guid.Empty);
        await Assert.That(created.FullName).IsEqualTo("Nora Lin");
        await Assert.That(created.Initials).IsEqualTo("NL");
        await Assert.That(created.Email).IsEqualTo("nora.lin@example.com");
        await Assert.That(created.PhoneNumber).IsEqualTo("+1 (555) 111-2222");
        await Assert.That(created.Gender).IsEqualTo(ContactGender.Female);
        await Assert.That(all.Count).IsEqualTo(7);
    }

    [Test]
    public async Task AddContactAsyncThrowsForNullInput()
    {
        MockContactService service = new();

        await Assert.That(() => service.AddContactAsync(null!))
            .Throws<ArgumentNullException>();
    }

    [Test]
    public async Task GetContactsAsyncHonorsCancelledToken()
    {
        MockContactService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetContactsAsync(cts.Token))
            .Throws<OperationCanceledException>();
    }

    [Test]
    public async Task AddContactAsyncHonorsCancelledToken()
    {
        MockContactService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.AddContactAsync(new NewContactInput(), cts.Token))
            .Throws<OperationCanceledException>();
    }
}
