using Bunit;

using DashStack.Blazor.Features.Invoice;
using DashStack.Blazor.Features.Invoice.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Tests;

public sealed class InvoicePageTests
{
    [Test]
    public async Task RendersDefaultInvoiceDetailsLineItemsAndTotal()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInvoiceService, MockInvoiceService>();

        var cut = context.Render<InvoicePage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Invoice");
        await Assert.That(cut.Markup).Contains("Virginia Walker");
        await Assert.That(cut.Markup).Contains("Austin Miller");
        await Assert.That(cut.Markup).Contains("12 Nov 2026");
        await Assert.That(cut.Markup).Contains("25 Dec 2026");
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(4);
        await Assert.That(cut.Find(".ds-invoice-total-value").TextContent).IsEqualTo("$4,640");
    }

    [Test]
    public async Task SwitchingInvoiceUpdatesDisplayedContentAndTotal()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInvoiceService, MockInvoiceService>();

        var cut = context.Render<InvoicePage>();

        await cut.Find("select[aria-label='Select invoice']").ChangeAsync(new() { Value = "INV-2026-002" });

        await Assert.That(cut.Markup).Contains("Northwind Retail");
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(5);
        await Assert.That(cut.Find(".ds-invoice-total-value").TextContent).IsEqualTo("$5,778");
    }

    [Test]
    public async Task ClickingSendShowsConfirmationBannerAndCanDismiss()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInvoiceService, MockInvoiceService>();

        var cut = context.Render<InvoicePage>();

        await cut.Find(".ds-btn-send").ClickAsync();

        var banner = cut.Find("[role='status']");
        await Assert.That(banner.TextContent).Contains("INV-2026-001");
        await Assert.That(banner.TextContent).Contains("Austin Miller");

        await cut.Find("button[aria-label='Dismiss notification']").ClickAsync();

        await Assert.That(cut.FindAll("[role='status']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task ClickingPrintInvokesWindowPrint()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInvoiceService, MockInvoiceService>();
        context.JSInterop.SetupVoid("window.print").SetVoidResult();

        var cut = context.Render<InvoicePage>();

        await cut.Find("button[aria-label='Print invoice']").ClickAsync();

        await Assert.That(context.JSInterop.Invocations["window.print"].Count).IsEqualTo(1);
    }

    [Test]
    public async Task ClickingPrintShowsErrorBannerWhenJsInteropFails()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IInvoiceService, MockInvoiceService>();
        context.JSInterop.SetupVoid("window.print").SetException(new JSException("Print blocked"));

        var cut = context.Render<InvoicePage>();

        await cut.Find("button[aria-label='Print invoice']").ClickAsync();

        var banner = cut.Find("[role='status']");
        await Assert.That(banner.ClassList).Contains("ds-invoice-banner-error");
        await Assert.That(banner.TextContent).Contains("Unable to open print preview");
    }
}
