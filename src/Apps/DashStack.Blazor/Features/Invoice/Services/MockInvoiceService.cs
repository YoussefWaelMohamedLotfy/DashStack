using DashStack.Blazor.Features.Invoice.Models;

namespace DashStack.Blazor.Features.Invoice.Services;

public sealed class MockInvoiceService : IInvoiceService
{
    private static readonly InvoiceSummary[] AvailableInvoices =
    [
        new("INV-2026-001", "INV-2026-001 — Allie Grater"),
        new("INV-2026-002", "INV-2026-002 — Northwind Retail"),
        new("INV-2026-003", "INV-2026-003 — Horizon Labs"),
    ];

    private static readonly Dictionary<string, InvoiceDocument> Invoices = new(StringComparer.OrdinalIgnoreCase)
    {
        ["INV-2026-001"] = new(
            InvoiceNumber: "INV-2026-001",
            From: new(
                "Virginia Walker",
                "9694 Krajcik Locks Suite 635"),
            To: new(
                "Austin Miller",
                "Brookview"),
            InvoiceDate: new DateOnly(2026, 11, 12),
            DueDate: new DateOnly(2026, 12, 25),
            Items:
            [
                new(1, "Children Toy", 2, 20m),
                new(2, "Makeup", 2, 50m),
                new(3, "Asus Laptop", 5, 100m),
                new(4, "Iphone X", 4, 1000m),
            ]),
        ["INV-2026-002"] = new(
            InvoiceNumber: "INV-2026-002",
            From: new(
                "DashStack Commerce",
                "410 Market Street Suite 1200"),
            To: new(
                "Northwind Retail",
                "8421 Pinehurst Drive, Seattle, WA"),
            InvoiceDate: new DateOnly(2026, 11, 18),
            DueDate: new DateOnly(2026, 12, 18),
            Items:
            [
                new(1, "Apple Watch Ultra", 3, 799m),
                new(2, "AirPods Max", 4, 549m),
                new(3, "MagSafe Charger Pack", 10, 39m),
                new(4, "Thunderbolt Dock Pro", 2, 249m),
                new(5, "Extended Care Plan", 3, 99m),
            ]),
        ["INV-2026-003"] = new(
            InvoiceNumber: "INV-2026-003",
            From: new(
                "DashStack Commerce",
                "410 Market Street Suite 1200"),
            To: new(
                "Horizon Labs",
                "2114 Meadowbrook Ave, Austin, TX"),
            InvoiceDate: new DateOnly(2026, 12, 2),
            DueDate: new DateOnly(2027, 1, 2),
            Items:
            [
                new(1, "Studio Display 27\"", 2, 1599m),
                new(2, "MacBook Pro 14\"", 2, 1999m),
                new(3, "Mechanical Keyboard", 6, 149m),
                new(4, "Ergonomic Desk Mat", 6, 45m),
            ]),
    };

    public IReadOnlyList<InvoiceSummary> GetAvailableInvoices() => AvailableInvoices;

    public Task<InvoiceDocument> GetInvoiceAsync(string invoiceNumber, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.IsNullOrWhiteSpace(invoiceNumber) && Invoices.TryGetValue(invoiceNumber, out var invoice))
        {
            return Task.FromResult(invoice);
        }

        return Task.FromResult(Invoices["INV-2026-001"]);
    }

    public Task SendInvoiceAsync(string invoiceNumber, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}
