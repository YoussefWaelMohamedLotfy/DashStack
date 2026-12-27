using System.Text.Json;

using DashStack.Blazor.Features.Contact.Models;
using DashStack.Blazor.Features.Contact.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Contact.Overview;

public partial class ContactPage : IDisposable
{
    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _saveCts;
    private int _disposed;

    [Inject]
    private IContactService ContactService { get; set; } = default!;

    private IReadOnlyList<ContactItem>? Contacts { get; set; }
    private bool IsAddModalOpen { get; set; }
    private bool IsSaving { get; set; }
    private string? StatusMessage { get; set; }
    private string? LoadErrorMessage { get; set; }
    private string? SaveErrorMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadContactsAsync();
    }

    private async Task LoadContactsAsync()
    {
        if (IsSaving || !TryBeginCts(isSave: false, out var token, out var previousCts))
        {
            return;
        }

        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        LoadErrorMessage = null;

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
        catch (Exception ex) when (IsRecoverableServiceException(ex))
        {
            if (!token.IsCancellationRequested)
            {
                LoadErrorMessage = "Unable to load contacts. Please try again.";
            }
        }
    }

    private void OpenAddModal()
    {
        StatusMessage = null;
        SaveErrorMessage = null;
        IsAddModalOpen = true;
    }

    private void CloseAddModal()
    {
        if (IsSaving)
        {
            return;
        }

        SaveErrorMessage = null;
        IsAddModalOpen = false;
    }

    private async Task SaveContactAsync(NewContactInput input)
    {
        if (IsSaving)
        {
            return;
        }

        IsSaving = true;
        SaveErrorMessage = null;

        CancellationToken token = default;
        ContactItem? created = null;
        try
        {
            if (!TryBeginCts(isSave: true, out token, out var previousSaveCts))
            {
                return;
            }

            if (previousSaveCts is not null)
            {
                await previousSaveCts.CancelAsync();
                previousSaveCts.Dispose();
            }

            var pendingLoadCts = Interlocked.Exchange(ref _loadCts, null);
            if (pendingLoadCts is not null)
            {
                await pendingLoadCts.CancelAsync();
                pendingLoadCts.Dispose();
            }

            if (token.IsCancellationRequested)
            {
                return;
            }

            created = await ContactService.AddContactAsync(input, token);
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
            // Superseded by component disposal.
        }
        catch (Exception ex) when (IsRecoverableServiceException(ex))
        {
            if (!token.IsCancellationRequested)
            {
                SaveErrorMessage = created is null
                    ? "Unable to save contact. Please try again."
                    : "Contact was added, but the list could not be refreshed. Please reload the page.";
            }
        }
        finally
        {
            IsSaving = false;
        }
    }

    private bool TryBeginCts(bool isSave, out CancellationToken token, out CancellationTokenSource? previousCts)
    {
        token = default;
        previousCts = null;

        if (Volatile.Read(ref _disposed) != 0)
        {
            return false;
        }

        var cts = new CancellationTokenSource();
        token = cts.Token;
        previousCts = isSave
            ? Interlocked.Exchange(ref _saveCts, cts)
            : Interlocked.Exchange(ref _loadCts, cts);

        if (Volatile.Read(ref _disposed) != 0)
        {
            var raceCts = isSave
                ? Interlocked.Exchange(ref _saveCts, null)
                : Interlocked.Exchange(ref _loadCts, null);
            raceCts?.Cancel();
            raceCts?.Dispose();
            return false;
        }

        return true;
    }

    private static bool IsRecoverableServiceException(Exception ex) =>
        ex is HttpRequestException or TimeoutException or InvalidOperationException or IOException or JsonException;

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        CancelAndDispose(Interlocked.Exchange(ref _loadCts, null));
        CancelAndDispose(Interlocked.Exchange(ref _saveCts, null));
    }

    private static void CancelAndDispose(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
