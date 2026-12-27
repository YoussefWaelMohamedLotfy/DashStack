using Bunit;

using DashStack.Blazor.Features.Contact.Models;
using DashStack.Blazor.Features.Contact.Overview;
using DashStack.Blazor.Features.Contact.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class ContactPageTests
{
    private const string FocusModulePath = "./Features/Contact/Overview/AddContactModal.razor.js";

    [Test]
    public async Task LoadsSeededContactsAndDisabledMessageButtonsOnInitialization()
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

        await Assert.That(cut.FindAll("a.ds-contact-message-btn").Count).IsEqualTo(0);

        var messageButtons = cut.FindAll("button.ds-contact-message-btn");
        await Assert.That(messageButtons.Count).IsEqualTo(6);
        await Assert.That(messageButtons[0].HasAttribute("disabled")).IsTrue();
        await Assert.That(messageButtons[0].GetAttribute("title")).IsEqualTo("Messaging coming soon");
    }

    [Test]
    public async Task ClickingAddNewContactOpensModalWithExpectedFieldsAndActivatesFocusTrap()
    {
        await using BunitContext context = new();
        var modalJs = SetupModalFocusJs(context);
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();

        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await Assert.That(cut.Find("[role='dialog']").GetAttribute("aria-modal")).IsEqualTo("true");
        await Assert.That(cut.Find("#add-contact-title").TextContent).IsEqualTo("Add New Contact");
        await Assert.That(cut.Find(".ds-photo-label").TextContent.Trim()).IsEqualTo("Photo upload coming soon");
        await Assert.That(cut.Find("#contact-first-name")).IsNotNull();
        await Assert.That(cut.Find("#contact-last-name")).IsNotNull();
        await Assert.That(cut.Find("#contact-email")).IsNotNull();
        await Assert.That(cut.Find("#contact-phone")).IsNotNull();
        await Assert.That(cut.Find("#contact-dob")).IsNotNull();
        await Assert.That(cut.Find("#contact-gender")).IsNotNull();
        await Assert.That(cut.Find("button[type='submit']").TextContent.Trim()).IsEqualTo("Add Now");
        await Assert.That(modalJs.Invocations.Count(i => i.Identifier == "activate")).IsEqualTo(1);
    }

    [Test]
    public async Task SubmittingValidContactAddsCardAndShowsStatus()
    {
        await using BunitContext context = new();
        var modalJs = SetupModalFocusJs(context);
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await FillValidContactFormAsync(cut);
        await cut.Find("form.ds-modal-form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(7);
        await Assert.That(cut.Markup).Contains("Elena Vance");
        await Assert.That(cut.Markup).Contains("elena.vance@example.com");
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Added Elena Vance to contacts.");
        await Assert.That(modalJs.Invocations.Count(i => i.Identifier == "deactivate")).IsEqualTo(1);
    }

    [Test]
    public async Task SubmittingEmptyFormKeepsModalOpenAndShowsValidationMessages()
    {
        await using BunitContext context = new();
        SetupModalFocusJs(context);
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
        var modalJs = SetupModalFocusJs(context);
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await cut.Find("button.ds-btn-secondary").ClickAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(6);
        await Assert.That(modalJs.Invocations.Count(i => i.Identifier == "deactivate")).IsEqualTo(1);
    }

    [Test]
    public async Task EscapeKeyClosesModalWithoutAddingContact()
    {
        await using BunitContext context = new();
        var modalJs = SetupModalFocusJs(context);
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await cut.Find(".ds-modal-backdrop").KeyDownAsync(Key.Escape);

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(6);
        await Assert.That(modalJs.Invocations.Count(i => i.Identifier == "deactivate")).IsEqualTo(1);
    }

    [Test]
    public async Task BackdropClickClosesModalWithoutAddingContact()
    {
        await using BunitContext context = new();
        var modalJs = SetupModalFocusJs(context);
        context.Services.AddScoped<IContactService, MockContactService>();

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();

        await cut.Find(".ds-modal-backdrop").ClickAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(6);
        await Assert.That(modalJs.Invocations.Count(i => i.Identifier == "deactivate")).IsEqualTo(1);
    }

    [Test]
    public async Task SavingDisablesSubmitSetsAriaBusyAndPreventsDuplicateSubmissions()
    {
        await using BunitContext context = new();
        SetupModalFocusJs(context);
        DeferredContactService service = new();
        context.Services.AddSingleton<IContactService>(service);

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();
        await FillValidContactFormAsync(cut);

        var firstSubmit = cut.Find("form.ds-modal-form").SubmitAsync();
        await service.AddStarted.Task;

        var submitButton = cut.Find("button[type='submit']");
        await Assert.That(submitButton.HasAttribute("disabled")).IsTrue();
        await Assert.That(submitButton.GetAttribute("aria-busy")).IsEqualTo("true");
        await Assert.That(cut.Find("button.ds-btn-secondary").HasAttribute("disabled")).IsTrue();
        await Assert.That(cut.Find("button.ds-modal-close").HasAttribute("disabled")).IsTrue();

        // Attempting to submit or dismiss while saving should be ignored.
        await cut.Find("form.ds-modal-form").SubmitAsync();
        await cut.Find(".ds-modal-backdrop").KeyDownAsync(Key.Escape);
        await cut.Find(".ds-modal-backdrop").ClickAsync();

        await Assert.That(service.AddCallCount).IsEqualTo(1);
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);

        service.CompleteAdd();
        await firstSubmit;

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(1);
    }

    [Test]
    public async Task SaveFailureShowsInlineErrorAndKeepsModalOpen()
    {
        await using BunitContext context = new();
        SetupModalFocusJs(context);
        FaultyContactService service = new(throwOnGet: false, throwOnAdd: true);
        context.Services.AddSingleton<IContactService>(service);

        var cut = context.Render<ContactPage>();
        await cut.Find("button.ds-add-contact-btn").ClickAsync();
        await FillValidContactFormAsync(cut);

        await cut.Find("form.ds-modal-form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);
        await Assert.That(cut.Find(".ds-modal-error[role='alert']").TextContent)
            .Contains("Unable to save contact. Please try again.");
        await Assert.That(cut.Find("button[type='submit']").HasAttribute("disabled")).IsFalse();
        await Assert.That(cut.Find("button[type='submit']").GetAttribute("aria-busy")).IsEqualTo("false");
    }

    [Test]
    public async Task LoadFailureShowsInlineErrorWithRetryButton()
    {
        await using BunitContext context = new();
        FaultyContactService service = new(throwOnGet: true, throwOnAdd: false);
        context.Services.AddSingleton<IContactService>(service);

        var cut = context.Render<ContactPage>();

        await Assert.That(cut.Find(".ds-contact-error[role='alert']").TextContent)
            .Contains("Unable to load contacts. Please try again.");

        service.ThrowOnGet = false;
        await cut.Find("button.ds-retry-btn").ClickAsync();

        await Assert.That(cut.FindAll(".ds-contact-error")).IsEmpty();
        await Assert.That(cut.FindAll(".ds-contact-card").Count).IsEqualTo(0);
    }

    private static BunitJSModuleInterop SetupModalFocusJs(BunitContext context)
    {
        var modalJs = context.JSInterop.SetupModule(FocusModulePath);
        modalJs.SetupVoid("activate", _ => true);
        modalJs.SetupVoid("deactivate", _ => true);
        return modalJs;
    }

    private static async Task FillValidContactFormAsync(IRenderedComponent<ContactPage> cut)
    {
        await cut.Find("#contact-first-name").ChangeAsync(new() { Value = "Elena" });
        await cut.Find("#contact-last-name").ChangeAsync(new() { Value = "Vance" });
        await cut.Find("#contact-email").ChangeAsync(new() { Value = "elena.vance@example.com" });
        await cut.Find("#contact-phone").ChangeAsync(new() { Value = "+1 (555) 333-4444" });
        await cut.Find("#contact-dob").ChangeAsync(new() { Value = "1993-08-21" });
        await cut.Find("#contact-gender").ChangeAsync(new() { Value = "Female" });
    }

    private sealed class DeferredContactService : IContactService
    {
        private readonly List<ContactItem> _contacts = [];
        private readonly TaskCompletionSource<ContactItem> _addTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource AddStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int AddCallCount { get; private set; }

        public Task<IReadOnlyList<ContactItem>> GetContactsAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<ContactItem> snapshot = [.. _contacts];
            return Task.FromResult(snapshot);
        }

        public Task<ContactItem> AddContactAsync(NewContactInput input, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(input);
            AddCallCount++;
            AddStarted.TrySetResult();
            return _addTcs.Task;
        }

        public void CompleteAdd()
        {
            var created = new ContactItem(
                Guid.NewGuid(),
                "Elena",
                "Vance",
                "elena.vance@example.com",
                "+1 (555) 333-4444",
                new DateOnly(1993, 8, 21),
                ContactGender.Female,
                ContactAccentTone.Blue);
            _contacts.Add(created);
            _addTcs.TrySetResult(created);
        }
    }

    private sealed class FaultyContactService(bool throwOnGet, bool throwOnAdd) : IContactService
    {
        public bool ThrowOnGet { get; set; } = throwOnGet;
        public bool ThrowOnAdd { get; set; } = throwOnAdd;

        public Task<IReadOnlyList<ContactItem>> GetContactsAsync(CancellationToken cancellationToken = default)
        {
            if (ThrowOnGet)
            {
                throw new HttpRequestException("Simulated load failure.");
            }

            return Task.FromResult<IReadOnlyList<ContactItem>>([]);
        }

        public Task<ContactItem> AddContactAsync(NewContactInput input, CancellationToken cancellationToken = default)
        {
            if (ThrowOnAdd)
            {
                throw new HttpRequestException("Simulated save failure.");
            }

            throw new InvalidOperationException("Unexpected call.");
        }
    }
}
