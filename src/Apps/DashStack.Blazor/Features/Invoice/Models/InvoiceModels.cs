namespace DashStack.Blazor.Features.Invoice.Models;

public sealed record InvoiceParty(
    string Name,
    string Address);

public sealed record InvoiceLineItem(
    int SerialNo,
    string Description,
    int Quantity,
    decimal BaseCost)
{
    public decimal TotalCost => Quantity * BaseCost;
}

public sealed record InvoiceSummary(
    string InvoiceNumber,
    string DisplayLabel);

public sealed record InvoiceDocument(
    string InvoiceNumber,
    InvoiceParty From,
    InvoiceParty To,
    DateOnly InvoiceDate,
    DateOnly DueDate,
    IReadOnlyList<InvoiceLineItem> Items)
{
    public decimal TotalAmount => Items.Sum(static item => item.TotalCost);
}
