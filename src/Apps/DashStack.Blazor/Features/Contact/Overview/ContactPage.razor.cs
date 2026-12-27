using DashStack.Blazor.Features.Contact.Models;
using DashStack.Blazor.Features.Contact.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Contact.Overview;

public partial class ContactPage : IDisposable
{
    private CancellationTokenSource? _loadCts;

    [Inject]
    private IContactService ContactService { get; set; } = default!;

    private IReadOnlyList<ContactItem>? Contacts { get; set; }
    private bool IsAddModalOpen { get; set; }
    private string? StatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadContactsAsync();
    }

    private async Task LoadContactsAsync()
    {
        var token = ResetCts();
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var contacts = await ContactService.GetContactsAsync(token);
            if (!token.IsCancellationRequested)
            {
                Contacts = contacts;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
    }

    private void OpenAddModal()
    {
        StatusMessage = null;
        IsAddModalOpen = true;
    }

    private void CloseAddModal()
    {
        IsAddModalOpen = false;
    }

    private async Task SaveContactAsync(NewContactInput input)
    {
        var token = ResetCts();
        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var created = await ContactService.AddContactAsync(input, token);
            var contacts = await ContactService.GetContactsAsync(token);
            if (!token.IsCancellationRequested)
            {
                Contacts = contacts;
                IsAddModalOpen = false;
                StatusMessage = $"Added {created.FullName} to contacts.";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded by a newer request or component disposal.
        }
    }

    private CancellationToken ResetCts()
    {
        var cts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            previousCts.Cancel();
            previousCts.Dispose();
        }

        return cts.Token;
    }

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
