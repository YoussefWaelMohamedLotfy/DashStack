using DashStack.Blazor.Features.Invoice.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockInvoiceServiceTests
{
    [Test]
    public async Task GetAvailableInvoicesReturnsExpectedOrder()
    {
        MockInvoiceService service = new();

        var invoices = service.GetAvailableInvoices();
        string[] numbers = [.. invoices.Select(static i => i.InvoiceNumber)];

        await Assert.That(numbers).IsEquivalentTo(
            ["INV-2026-001", "INV-2026-002", "INV-2026-003"],
            CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("INV-2026-001", 4, 4640)]
    [Arguments("INV-2026-002", 5, 5778)]
    [Arguments("INV-2026-003", 4, 8360)]
    public async Task GetInvoiceAsyncReturnsExpectedItemsAndTotal(string invoiceNumber, int expectedItemCount, int expectedTotal)
    {
        MockInvoiceService service = new();

        var invoice = await service.GetInvoiceAsync(invoiceNumber);

        await Assert.That(invoice.InvoiceNumber).IsEqualTo(invoiceNumber);
        await Assert.That(invoice.Items.Count).IsEqualTo(expectedItemCount);
        await Assert.That(invoice.TotalAmount).IsEqualTo((decimal)expectedTotal);
    }

    [Test]
    public async Task GetInvoiceAsyncFallsBackToDefaultInvoiceForUnknownNumber()
    {
        MockInvoiceService service = new();

        var invoice = await service.GetInvoiceAsync("INV-UNKNOWN");

        await Assert.That(invoice.InvoiceNumber).IsEqualTo("INV-2026-001");
    }

    [Test]
    public async Task GetInvoiceAsyncHonorsCancelledToken()
    {
        MockInvoiceService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetInvoiceAsync("INV-2026-001", cts.Token))
            .Throws<OperationCanceledException>();
    }

    [Test]
    public async Task SendInvoiceAsyncHonorsCancelledToken()
    {
        MockInvoiceService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.SendInvoiceAsync("INV-2026-001", cts.Token))
            .Throws<OperationCanceledException>();
    }
}
