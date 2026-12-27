using DashStack.Blazor.Features.Contact.Models;

namespace DashStack.Blazor.Features.Contact.Services;

public interface IContactService
{
    Task<IReadOnlyList<ContactItem>> GetContactsAsync(CancellationToken cancellationToken = default);

    Task<ContactItem> AddContactAsync(NewContactInput input, CancellationToken cancellationToken = default);
}
