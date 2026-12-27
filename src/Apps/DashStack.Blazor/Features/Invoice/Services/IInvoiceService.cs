using DashStack.Blazor.Features.Invoice.Models;

namespace DashStack.Blazor.Features.Invoice.Services;

public interface IInvoiceService
{
    IReadOnlyList<InvoiceSummary> GetAvailableInvoices();

    Task<InvoiceDocument> GetInvoiceAsync(string invoiceNumber, CancellationToken cancellationToken = default);

    Task SendInvoiceAsync(string invoiceNumber, CancellationToken cancellationToken = default);
}
