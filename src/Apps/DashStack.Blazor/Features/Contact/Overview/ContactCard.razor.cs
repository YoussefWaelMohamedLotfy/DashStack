using DashStack.Blazor.Features.Contact.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.Contact.Overview;

public partial class ContactCard
{
    [Parameter, EditorRequired]
    public ContactItem Contact { get; set; } = default!;

    private string GetAccentClass() => Contact.AccentTone switch
    {
        ContactAccentTone.Purple => "ds-contact-accent-purple",
        ContactAccentTone.Teal => "ds-contact-accent-teal",
        ContactAccentTone.Amber => "ds-contact-accent-amber",
        ContactAccentTone.Rose => "ds-contact-accent-rose",
        ContactAccentTone.Indigo => "ds-contact-accent-indigo",
        _ => "ds-contact-accent-blue",
    };
}
