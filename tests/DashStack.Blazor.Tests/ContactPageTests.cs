using Bunit;

using DashStack.Blazor.Features.Contact.Overview;
using DashStack.Blazor.Features.Contact.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class ContactPageTests
{
    [Test]
    public async Task LoadsSeededContactsAndMessageLinksOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Contact");
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Jason Price");
        await Assert.That(cut.Markup).Contains("Duane Dean");
        await Assert.That(cut.Markup).Contains("Jonathan Barker");
        await Assert.That(cut.Markup).Contains("Rosie Glover");
        await Assert.That(cut.Markup).Contains("Patrick Greer");
        await Assert.That(cut.Markup).Contains("Darrell Ortega");

        var messageLinks = cut.FindAll("a.ds-contact-message-btn");
        await Assert.That(messageLinks.Count).IsEqualTo(6);
        await Assert.That(messageLinks[0].GetAttribute("href")).IsEqualTo("/inbox");
    }

    [Test]
    public async Task ClickingAddNewContactOpensModalWithExpectedFields()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();

        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await Assert.That(cut.Find("[role='dialog']").GetAttribute("aria-modal")).IsEqualTo("true");
        await Assert.That(cut.Find("#add-contact-title").TextContent).IsEqualTo("Add New Contact");
        await Assert.That(cut.Find("#contact-first-name")).IsNotNull();
        await Assert.That(cut.Find("#contact-last-name")).IsNotNull();
        await Assert.That(cut.Find("#contact-email")).IsNotNull();
        await Assert.That(cut.Find("#contact-phone")).IsNotNull();
        await Assert.That(cut.Find("#contact-dob")).IsNotNull();
        await Assert.That(cut.Find("#contact-gender")).IsNotNull();
        await Assert.That(cut.Find("button[type='submit']").TextContent.Trim()).IsEqualTo("Add Now");
    }

    [Test]
    public async Task SubmittingValidContactAddsCardAndShowsStatus()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await cut.Find("#contact-first-name").ChangeAsync(new() { Value = "Elena" });
        await cut.Find("#contact-last-name").ChangeAsync(new() { Value = "Vance" });
        await cut.Find("#contact-email").ChangeAsync(new() { Value = "elena.vance@example.com" });
        await cut.Find("#contact-phone").ChangeAsync(new() { Value = "+1 (555) 333-4444" });
        await cut.Find("#contact-dob").ChangeAsync(new() { Value = "1993-08-21" });
        await cut.Find("#contact-gender").ChangeAsync(new() { Value = "Female" });

        await cut.Find("form.ds-modal-form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(7);
        await Assert.That(cut.Markup).Contains("Elena Vance");
        await Assert.That(cut.Markup).Contains("elena.vance@example.com");
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Added Elena Vance to contacts.");
    }

    [Test]
    public async Task SubmittingEmptyFormKeepsModalOpenAndShowsValidationMessages()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await cut.Find("form.ds-modal-form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("First name is required.");
        await Assert.That(cut.Markup).Contains("Email address is required.");
    }

    [Test]
    public async Task CancelClosesModalWithoutAddingContact()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await cut.Find("button.ds-btn-secondary").ClickAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(6);
    }
}
