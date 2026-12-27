using Bunit;

using DashStack.Blazor.Components.Layout;

using Microsoft.Extensions.DependencyInjection;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MainLayoutTests
{
    [Test]
    public async Task RendersAllSixteenRoutesAsEnabledNavLinks()
    {
        await using BunitContext context = CreateContext();

        var cut = context.Render<MainLayout>();

        var navRows = cut.FindAll(".ds-nav-row");
        var activeLinks = cut.FindAll("a.ds-nav-link");
        var disabledItems = cut.FindAll("span.ds-nav-link.ds-nav-disabled");

        await Assert.That(navRows.Count).IsEqualTo(16);
        string?[] expectedHrefs =
        [
            "/",
            "/products",
            "/favorites",
            "/inbox",
            "/orders",
            "/stock",
            "/pricing",
            "/calendar",
            "/todo",
            "/contact",
            "/invoice",
            "/ui-elements",
            "/team",
            "/table",
            "/settings",
            "/login",
        ];
        await Assert.That(activeLinks.Select(link => link.GetAttribute("href")).ToArray())
            .IsEquivalentTo(expectedHrefs, CollectionOrdering.Matching);
        await Assert.That(disabledItems.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ActiveNavLinksExposeTitleAndAriaLabelForCollapsedSidebar()
    {
        await using BunitContext context = CreateContext();

        var cut = context.Render<MainLayout>();

        await cut.Find("button[aria-label='Toggle sidebar']").ClickAsync();

        var shell = cut.Find(".ds-shell");
        await Assert.That(shell.ClassList.Contains("ds-sidebar-collapsed")).IsTrue();
        await Assert.That(cut.Find("button[aria-label='Toggle sidebar']").GetAttribute("aria-expanded")).IsEqualTo("false");

        var activeLinks = cut.FindAll("a.ds-nav-link");
        (string? Title, string? AriaLabel)[] expectedLabels =
        [
            ("Dashboard", "Dashboard"),
            ("Products", "Products"),
            ("Favorites", "Favorites"),
            ("Inbox", "Inbox"),
            ("Order Lists", "Order Lists"),
            ("Product Stock", "Product Stock"),
            ("Pricing", "Pricing"),
            ("Calendar", "Calendar"),
            ("To-Do", "To-Do"),
            ("Contact", "Contact"),
            ("Invoice", "Invoice"),
            ("UI Elements", "UI Elements"),
            ("Team", "Team"),
            ("Table", "Table"),
            ("Settings", "Settings"),
            ("Logout", "Logout"),
        ];
        await Assert.That(activeLinks.Select(link => (link.GetAttribute("title"), link.GetAttribute("aria-label"))).ToArray())
            .IsEquivalentTo(expectedLabels, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ClickingActiveNavLinkClosesMobileMenu()
    {
        await using BunitContext context = CreateContext();

        var cut = context.Render<MainLayout>();

        var toggleButton = cut.Find("button[aria-label='Toggle navigation menu']");
        await toggleButton.ClickAsync();

        await Assert.That(cut.Find(".ds-shell").ClassList.Contains("ds-mobile-open")).IsTrue();
        await Assert.That(toggleButton.GetAttribute("aria-expanded")).IsEqualTo("true");

        await cut.Find("a.ds-nav-link[href='/']").ClickAsync();

        await Assert.That(cut.Find(".ds-shell").ClassList.Contains("ds-mobile-open")).IsFalse();
        await Assert.That(cut.Find("button[aria-label='Toggle navigation menu']").GetAttribute("aria-expanded")).IsEqualTo("false");
    }

    private static BunitContext CreateContext()
    {
        BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddBootstrapBlazor();
        return context;
    }
}
