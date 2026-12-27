using System.Globalization;

using DashStack.Blazor.Features.Invoice.Models;
using DashStack.Blazor.Features.Invoice.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.Invoice;

public partial class InvoicePage : IDisposable
{
    private const string DefaultInvoiceNumber = "INV-2026-001";
    private CancellationTokenSource? _loadCts;

    [Inject]
    private IInvoiceService InvoiceService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private IReadOnlyList<InvoiceSummary> AvailableInvoices { get; set; } = [];
    private string SelectedInvoiceNumber { get; set; } = DefaultInvoiceNumber;
    private InvoiceDocument? CurrentInvoice { get; set; }
    private bool IsSending { get; set; }
    private string? StatusMessage { get; set; }
    private bool IsErrorStatus { get; set; }

    protected override async Task OnInitializedAsync()
    {
        AvailableInvoices = InvoiceService.GetAvailableInvoices();
        SelectedInvoiceNumber = AvailableInvoices.Count > 0
            ? AvailableInvoices[0].InvoiceNumber
            : DefaultInvoiceNumber;

        await LoadInvoiceAsync(SelectedInvoiceNumber);
    }

    private async Task HandleInvoiceChangedAsync(ChangeEventArgs e)
    {
        var invoiceNumber = e.Value?.ToString();
        if (!string.IsNullOrWhiteSpace(invoiceNumber))
        {
            DismissStatus();
            await LoadInvoiceAsync(invoiceNumber);
        }
    }

    private async Task LoadInvoiceAsync(string invoiceNumber)
    {
        SelectedInvoiceNumber = invoiceNumber;

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var invoice = await InvoiceService.GetInvoiceAsync(invoiceNumber, token);
            if (!token.IsCancellationRequested &&
                string.Equals(SelectedInvoiceNumber, invoiceNumber, StringComparison.Ordinal))
            {
                CurrentInvoice = invoice;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer invoice selection or component disposal.
        }
    }

    private async Task PrintInvoiceAsync()
    {
        try
        {
            await JsRuntime.InvokeVoidAsync("window.print", CancellationToken.None);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or InvalidOperationException or TaskCanceledException)
        {
            IsErrorStatus = true;
            StatusMessage = "Unable to open print preview in this browser context.";
        }
    }

    private async Task SendInvoiceAsync()
    {
        if (CurrentInvoice is null || IsSending)
        {
            return;
        }

        IsSending = true;
        StatusMessage = null;
        IsErrorStatus = false;

        try
        {
            await InvoiceService.SendInvoiceAsync(CurrentInvoice.InvoiceNumber, CancellationToken.None);
            StatusMessage = $"Invoice {CurrentInvoice.InvoiceNumber} sent to {CurrentInvoice.To.Name}.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException)
        {
            IsErrorStatus = true;
            StatusMessage = $"Failed to send invoice {CurrentInvoice.InvoiceNumber}. Please try again.";
        }
        finally
        {
            IsSending = false;
        }
    }

    private void DismissStatus()
    {
        StatusMessage = null;
        IsErrorStatus = false;
    }

    private static string FormatDate(DateOnly date) =>
        date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    private static string FormatCurrency(decimal amount) =>
        amount.ToString("$#,0", CultureInfo.InvariantCulture);

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        var cts = Interlocked.Exchange(ref _loadCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
