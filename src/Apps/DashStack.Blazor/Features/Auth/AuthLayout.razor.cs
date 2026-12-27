using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Features.Auth;

public partial class AuthLayout
{
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private bool IsDarkMode { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            var currentTheme = await JsRuntime.InvokeAsync<string>("dashStackTheme.get");
            var dark = string.Equals(currentTheme, "dark", StringComparison.OrdinalIgnoreCase);
            if (dark != IsDarkMode)
            {
                IsDarkMode = dark;
                StateHasChanged();
            }
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }

    private async Task ToggleThemeAsync()
    {
        var nextTheme = IsDarkMode ? "light" : "dark";
        try
        {
            var applied = await JsRuntime.InvokeAsync<string>("dashStackTheme.set", nextTheme);
            IsDarkMode = string.Equals(applied, "dark", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore interop failures during circuit teardown or restricted browser environments.
        }
    }
}
