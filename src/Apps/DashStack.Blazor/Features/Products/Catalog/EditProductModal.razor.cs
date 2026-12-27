using DashStack.Blazor.Features.Products.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace DashStack.Blazor.Features.Products.Catalog;

public partial class EditProductModal
{
    [Parameter]
    public ProductEditModel? Model { get; set; }

    [Parameter]
    public EventCallback<ProductEditModel> OnSave { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    private async Task HandleSubmitAsync()
    {
        if (Model is not null)
        {
            await OnSave.InvokeAsync(Model);
        }
    }

    private Task HandleCancelAsync() => OnCancel.InvokeAsync();

    private Task HandleBackdropClickAsync() => OnCancel.InvokeAsync();

    private async Task HandleKeyDownAsync(KeyboardEventArgs e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            await OnCancel.InvokeAsync();
        }
    }
}
