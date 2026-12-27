using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace DashStack.Blazor.Components.Layout;

public partial class MainLayout
{
    public MainLayout()
    {
        ThemeChangedCallback = EventCallback.Factory.Create<bool>(this, HandleThemeChanged);
    }

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    private EventCallback<bool> ThemeChangedCallback { get; }
    private bool IsSidebarCollapsed { get; set; }
    private bool IsMobileMenuOpen { get; set; }
    private bool IsDarkMode { get; set; }
    private string SearchQuery { get; set; } = string.Empty;

    private static readonly NavMenuItem[] PrimaryNavItems =
    [
        new("Dashboard", "/", "bi-speedometer2", NavLinkMatch.All, IsAvailable: true),
        new("Products", "#products", "bi-grid", NavLinkMatch.Prefix, IsAvailable: false),
        new("Favorites", "#favorites", "bi-heart", NavLinkMatch.Prefix, IsAvailable: false),
        new("Inbox", "#inbox", "bi-chat-left-text", NavLinkMatch.Prefix, IsAvailable: false),
        new("Order Lists", "#orders", "bi-card-checklist", NavLinkMatch.Prefix, IsAvailable: false),
        new("Product Stock", "#stock", "bi-box-seam", NavLinkMatch.Prefix, IsAvailable: false),
    ];

    private static readonly NavMenuItem[] PageNavItems =
    [
        new("Pricing", "#pricing", "bi-gift", NavLinkMatch.Prefix, IsAvailable: false),
        new("Calendar", "#calendar", "bi-calendar3", NavLinkMatch.Prefix, IsAvailable: false),
        new("To-Do", "#todo", "bi-clipboard-check", NavLinkMatch.Prefix, IsAvailable: false),
        new("Contact", "#contact", "bi-people", NavLinkMatch.Prefix, IsAvailable: false),
        new("Invoice", "#invoice", "bi-receipt", NavLinkMatch.Prefix, IsAvailable: false),
        new("UI Elements", "#ui-elements", "bi-bar-chart", NavLinkMatch.Prefix, IsAvailable: false),
        new("Team", "#team", "bi-person-badge", NavLinkMatch.Prefix, IsAvailable: false),
        new("Table", "#table", "bi-table", NavLinkMatch.Prefix, IsAvailable: false),
    ];

    private static readonly NavMenuItem[] FooterNavItems =
    [
        new("Settings", "/settings", "bi-gear", NavLinkMatch.Prefix, IsAvailable: true),
        new("Logout", "#logout", "bi-box-arrow-right", NavLinkMatch.Prefix, IsAvailable: false),
    ];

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

    private void ToggleDesktopSidebar()
    {
        IsSidebarCollapsed = !IsSidebarCollapsed;
    }

    private void ToggleMobileMenu()
    {
        IsMobileMenuOpen = !IsMobileMenuOpen;
    }

    private void CloseMobileMenu()
    {
        IsMobileMenuOpen = false;
    }

    private void HandleThemeChanged(bool isDarkMode)
    {
        IsDarkMode = isDarkMode;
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

    private sealed record NavMenuItem(
        string Label,
        string Href,
        string IconClass,
        NavLinkMatch Match,
        bool IsAvailable);
}
