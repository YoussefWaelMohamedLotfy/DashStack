using Bunit;

using DashStack.Blazor.Components.Layout;
using DashStack.Blazor.Features.Favorites;
using DashStack.Blazor.Features.Favorites.Models;
using DashStack.Blazor.Features.Favorites.Services;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class FavoritesPageTests
{
    [Test]
    public async Task RendersSixFavoritedProductCardsOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Favorites");
        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Apple Watch Series 4");
        await Assert.That(cut.Markup).Contains("Camera Tripod");
    }

    [Test]
    public async Task UnfavoritingAllShowsEmptyStateAndRestoreBringsThemBack()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        for (var i = 0; i < 6; i++)
        {
            await cut.Find(".ds-fav-heart-btn").ClickAsync();
        }

        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(0);
        await Assert.That(cut.Find(".ds-fav-empty-title").TextContent).IsEqualTo("No favorites yet");

        await cut.Find(".ds-fav-empty-btn").ClickAsync();

        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Default favorites restored.");
    }

    [Test]
    public async Task EditingProductUpdatesCardDetails()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Apple Watch Ultra" });
        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "199.99" });
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Apple Watch Ultra");
        await Assert.That(cut.Markup).Contains("$199.99");
        await Assert.That(context.JSInterop.Invocations.Select(i => i.Identifier)).Contains("dashStackModal.open");
        await Assert.That(context.JSInterop.Invocations.Select(i => i.Identifier)).Contains("dashStackModal.close");
    }

    [Test]
    public async Task ClosingEditModalWorksViaCloseButtonCancelButtonBackdropAndEscape()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        // Close button
        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);
        await cut.Find(".btn-close").ClickAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);

        // Cancel button
        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find(".ds-fav-cancel-btn").ClickAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);

        // Backdrop click
        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find(".ds-fav-modal-backdrop").ClickAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);

        // Escape key
        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find("[role='dialog']").KeyDownAsync(Key.Escape);
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task EditModalShowsValidationErrorsForInvalidInput()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();

        await cut.Find(".ds-fav-edit-btn").ClickAsync();

        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "   " });
        await cut.Find("form").SubmitAsync();
        await Assert.That(cut.Find("[role='alert']").TextContent).IsEqualTo("Product name is required.");
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);

        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Apple Watch Series 4" });
        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "not-a-number" });
        await cut.Find("form").SubmitAsync();
        await Assert.That(cut.Find("[role='alert']").TextContent).IsEqualTo("Price must be a valid number.");

        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "1,2" });
        await cut.Find("form").SubmitAsync();
        await Assert.That(cut.Find("[role='alert']").TextContent).IsEqualTo("Price must be a valid number.");

        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "-12.50" });
        await cut.Find("form").SubmitAsync();
        await Assert.That(cut.Find("[role='alert']").TextContent).IsEqualTo("Price must be zero or greater.");
    }

    [Test]
    public async Task GetFavoritesFailureStopsLoadingAndShowsErrorStateWithRetry()
    {
        await using BunitContext context = new();
        var shouldFail = true;
        MockFavoritesService inner = new();
        context.Services.AddScoped<IFavoritesService>(_ => new DelegatingFavoritesService(
            getFavorites: token => shouldFail
                ? Task.FromException<IReadOnlyList<FavoriteProduct>>(new HttpRequestException("Network failure"))
                : inner.GetFavoritesAsync(token),
            toggleFavorite: inner.ToggleFavoriteAsync,
            updateProduct: inner.UpdateProductAsync,
            restoreDefaults: inner.RestoreDefaultsAsync));

        var cut = context.Render<FavoritesPage>();

        await Assert.That(cut.FindAll(".spinner-border").Count).IsEqualTo(0);
        await Assert.That(cut.Find(".ds-fav-empty-title").TextContent).IsEqualTo("Unable to load favorites");
        await Assert.That(cut.Find("[role='alert']").TextContent).Contains("Unable to load favorites");

        shouldFail = false;
        await cut.Find(".ds-fav-empty-btn").ClickAsync();

        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(6);
        await Assert.That(cut.FindAll(".ds-fav-status-error").Count).IsEqualTo(0);
    }

    [Test]
    public async Task MutationFailuresShowFeedbackWithoutCrashing()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        MockFavoritesService inner = new();
        context.Services.AddScoped<IFavoritesService>(_ => new DelegatingFavoritesService(
            getFavorites: inner.GetFavoritesAsync,
            toggleFavorite: (_, _) => Task.FromException<FavoriteProduct>(new KeyNotFoundException("Missing")),
            updateProduct: (_, _, _, _) => Task.FromException<FavoriteProduct>(new HttpRequestException("Timeout")),
            restoreDefaults: _ => Task.FromException<IReadOnlyList<FavoriteProduct>>(new HttpRequestException("Down"))));

        var cut = context.Render<FavoritesPage>();

        await cut.Find(".ds-fav-heart-btn").ClickAsync();
        await Assert.That(cut.Find("[role='alert']").TextContent).Contains("no longer available");

        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Updated Name" });
        await cut.Find("form").SubmitAsync();
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);
        await Assert.That(cut.Find(".ds-fav-error").TextContent).Contains("Unable to save product changes");
    }

    [Test]
    public async Task RestoreDefaultsFailureShowsErrorStatus()
    {
        await using BunitContext context = new();
        MockFavoritesService inner = new();
        context.Services.AddScoped<IFavoritesService>(_ => new DelegatingFavoritesService(
            getFavorites: inner.GetFavoritesAsync,
            toggleFavorite: inner.ToggleFavoriteAsync,
            updateProduct: inner.UpdateProductAsync,
            restoreDefaults: _ => Task.FromException<IReadOnlyList<FavoriteProduct>>(new HttpRequestException("Down"))));

        var cut = context.Render<FavoritesPage>();

        await cut.Find(".ds-fav-heart-btn").ClickAsync();
        await cut.Find(".ds-fav-restore-btn").ClickAsync();

        await Assert.That(cut.Find("[role='alert']").TextContent).Contains("Unable to restore default favorites");
    }

    [Test]
    public async Task ConcurrentMutationsAreSerializedAndNotCanceled()
    {
        await using BunitContext context = new();
        MockFavoritesService inner = new();
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callCount = 0;
        var canceledCount = 0;

        context.Services.AddScoped<IFavoritesService>(_ => new DelegatingFavoritesService(
            getFavorites: inner.GetFavoritesAsync,
            toggleFavorite: async (id, token) =>
            {
                using var registration = token.Register(() => Interlocked.Increment(ref canceledCount));
                var currentCall = Interlocked.Increment(ref callCount);
                if (currentCall == 1)
                {
                    firstStarted.TrySetResult();
                    await releaseFirst.Task;
                }

                return await inner.ToggleFavoriteAsync(id, token);
            },
            updateProduct: inner.UpdateProductAsync,
            restoreDefaults: inner.RestoreDefaultsAsync));

        var cut = context.Render<FavoritesPage>();
        var hearts = cut.FindAll(".ds-fav-heart-btn");

        var firstToggle = hearts[0].ClickAsync();
        await firstStarted.Task;
        var secondToggle = hearts[1].ClickAsync();

        releaseFirst.TrySetResult();
        await Task.WhenAll(firstToggle, secondToggle);

        await Assert.That(canceledCount).IsEqualTo(0);
        await Assert.That(cut.FindAll(".ds-fav-card").Count).IsEqualTo(4);
    }

    [Test]
    public async Task SaveEditCapturesProductValuesAndDisablesSubmitWhileInFlight()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        MockFavoritesService inner = new();
        var saveStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSave = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        context.Services.AddScoped<IFavoritesService>(_ => new DelegatingFavoritesService(
            getFavorites: inner.GetFavoritesAsync,
            toggleFavorite: inner.ToggleFavoriteAsync,
            updateProduct: async (id, name, price, token) =>
            {
                saveStarted.TrySetResult();
                await releaseSave.Task;
                return await inner.UpdateProductAsync(id, name, price, token);
            },
            restoreDefaults: inner.RestoreDefaultsAsync));

        var cut = context.Render<FavoritesPage>();

        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Watch Pro" });
        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "249.50" });

        var saveTask = cut.Find("form").SubmitAsync();
        await saveStarted.Task;

        await Assert.That(cut.Find(".ds-fav-save-btn").HasAttribute("disabled")).IsTrue();

        // Close dialog while save is still in flight; captured product ID/name/price must still succeed.
        await cut.Find(".ds-fav-cancel-btn").ClickAsync();
        releaseSave.TrySetResult();
        await saveTask;

        await Assert.That(cut.Markup).Contains("Watch Pro");
        await Assert.That(cut.Markup).Contains("$249.50");
    }

    [Test]
    public async Task QueuedSaveEditBailsOutWhenEarlierToggleClosesDialog()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        MockFavoritesService inner = new();
        var toggleStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseToggle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var updateCalled = false;

        context.Services.AddScoped<IFavoritesService>(_ => new DelegatingFavoritesService(
            getFavorites: inner.GetFavoritesAsync,
            toggleFavorite: async (id, token) =>
            {
                toggleStarted.TrySetResult();
                await releaseToggle.Task;
                return await inner.ToggleFavoriteAsync(id, token);
            },
            updateProduct: (id, name, price, token) =>
            {
                updateCalled = true;
                return inner.UpdateProductAsync(id, name, price, token);
            },
            restoreDefaults: inner.RestoreDefaultsAsync));

        var cut = context.Render<FavoritesPage>();

        var toggleTask = cut.Find(".ds-fav-heart-btn").ClickAsync();
        await toggleStarted.Task;

        await cut.Find(".ds-fav-edit-btn").ClickAsync();
        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Stale Edit" });
        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "999.00" });

        var saveTask = cut.Find("form").SubmitAsync();
        releaseToggle.TrySetResult();
        await Task.WhenAll(toggleTask, saveTask);

        await Assert.That(updateCalled).IsFalse();
        await Assert.That(cut.Markup).DoesNotContain("Stale Edit");
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Removed");
        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task LoadingIndicatorPlacesStatusRoleOnContainerNotHiddenSpinner()
    {
        await using BunitContext context = new();
        var loadTcs = new TaskCompletionSource<IReadOnlyList<FavoriteProduct>>(TaskCreationOptions.RunContinuationsAsynchronously);
        MockFavoritesService inner = new();

        context.Services.AddScoped<IFavoritesService>(_ => new DelegatingFavoritesService(
            getFavorites: _ => loadTcs.Task,
            toggleFavorite: inner.ToggleFavoriteAsync,
            updateProduct: inner.UpdateProductAsync,
            restoreDefaults: inner.RestoreDefaultsAsync));

        var cut = context.Render<FavoritesPage>();

        var statusContainer = cut.Find("[role='status']");
        await Assert.That(statusContainer.TextContent).Contains("Loading favorites...");
        await Assert.That(statusContainer.GetAttribute("aria-hidden")).IsNull();

        var spinner = cut.Find(".spinner-border");
        await Assert.That(spinner.GetAttribute("aria-hidden")).IsEqualTo("true");
        await Assert.That(spinner.GetAttribute("role")).IsNull();

        loadTcs.TrySetResult([]);
    }

    [Test]
    public async Task DisposingWithOpenEditDialogClosesModalInterop()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IFavoritesService, MockFavoritesService>();

        var cut = context.Render<FavoritesPage>();
        await cut.Find(".ds-fav-edit-btn").ClickAsync();

        await Assert.That(context.JSInterop.Invocations.Count(i => i.Identifier == "dashStackModal.close")).IsEqualTo(0);

        await cut.Instance.DisposeAsync();

        await Assert.That(context.JSInterop.Invocations.Count(i => i.Identifier == "dashStackModal.close")).IsEqualTo(1);
    }

    [Test]
    public async Task MainLayoutExposesActiveFavoritesNavigationLink()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddBootstrapBlazor();

        var cut = context.Render<MainLayout>();
        var favoritesLink = cut.FindAll("a.ds-nav-link")
            .Single(anchor => anchor.TextContent.Contains("Favorites", StringComparison.Ordinal));

        await Assert.That(favoritesLink.GetAttribute("href")).IsEqualTo("/favorites");
        await Assert.That(favoritesLink.ClassList).DoesNotContain("ds-nav-disabled");

        var nav = context.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/favorites");
        await Assert.That(nav.Uri).EndsWith("/favorites");
    }

    private sealed class DelegatingFavoritesService(
        Func<CancellationToken, Task<IReadOnlyList<FavoriteProduct>>> getFavorites,
        Func<string, CancellationToken, Task<FavoriteProduct>> toggleFavorite,
        Func<string, string, decimal, CancellationToken, Task<FavoriteProduct>> updateProduct,
        Func<CancellationToken, Task<IReadOnlyList<FavoriteProduct>>> restoreDefaults) : IFavoritesService
    {
        public Task<IReadOnlyList<FavoriteProduct>> GetFavoritesAsync(CancellationToken cancellationToken = default) =>
            getFavorites(cancellationToken);

        public Task<FavoriteProduct> ToggleFavoriteAsync(string productId, CancellationToken cancellationToken = default) =>
            toggleFavorite(productId, cancellationToken);

        public Task<FavoriteProduct> UpdateProductAsync(
            string productId,
            string name,
            decimal price,
            CancellationToken cancellationToken = default) =>
            updateProduct(productId, name, price, cancellationToken);

        public Task<IReadOnlyList<FavoriteProduct>> RestoreDefaultsAsync(CancellationToken cancellationToken = default) =>
            restoreDefaults(cancellationToken);
    }
}
