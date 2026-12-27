using Bunit;

using DashStack.Blazor.Features.Products.Catalog;
using DashStack.Blazor.Features.Products.Models;
using DashStack.Blazor.Features.Products.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class ProductsPageTests
{
    private const string EditProductModalModulePath = "./Features/Products/Catalog/EditProductModal.razor.js";

    [Test]
    public async Task RendersPromoBannerAndProductGridOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();

        var cut = context.Render<ProductsPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Products");
        await Assert.That(cut.Find(".ds-promo-banner")).IsNotNull();
        await Assert.That(cut.Markup).Contains("September 12-22");
        await Assert.That(cut.FindAll(".ds-product-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Apple Watch Series 4");
        await Assert.That(cut.Markup).Contains("$120.00");
        await Assert.That(cut.Markup).Contains("(131)");
    }

    [Test]
    public async Task ClickingFavoriteButtonTogglesFavoriteState()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();

        var cut = context.Render<ProductsPage>();
        var favoriteButton = cut.Find("button[aria-label='Favorite Apple Watch Series 4']");

        await favoriteButton.ClickAsync(new());

        var updatedButton = cut.Find("button[aria-label='Favorite Apple Watch Series 4']");
        await Assert.That(updatedButton.GetAttribute("aria-pressed")).IsEqualTo("true");
    }

    [Test]
    public async Task EditingProductOpensModalAndSavesChanges()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();
        var module = context.JSInterop.SetupModule(EditProductModalModulePath);
        module.SetupVoid("activateFocusTrap", _ => true).SetVoidResult();
        module.SetupVoid("deactivateFocusTrap", _ => true).SetVoidResult();

        var cut = context.Render<ProductsPage>();
        await cut.Find(".ds-edit-product-btn").ClickAsync(new());

        await Assert.That(cut.Find("[role='dialog']")).IsNotNull();
        module.VerifyInvoke("activateFocusTrap");

        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = "Apple Watch SE" });
        await cut.Find("#edit-product-price").ChangeAsync(new() { Value = "249.99" });
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        await Assert.That(cut.Markup).Contains("Apple Watch SE");
        await Assert.That(cut.Markup).Contains("$249.99");
        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Apple Watch SE");
        var deactivateInvocation = module.VerifyInvoke("deactivateFocusTrap");
        await Assert.That(deactivateInvocation.Arguments[1] is true).IsTrue();
    }

    [Test]
    public async Task PressingEscapeClosesEditModalAndRestoresFocus()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();
        var module = context.JSInterop.SetupModule(EditProductModalModulePath);
        module.SetupVoid("activateFocusTrap", _ => true).SetVoidResult();
        module.SetupVoid("deactivateFocusTrap", _ => true).SetVoidResult();

        var cut = context.Render<ProductsPage>();
        await cut.Find(".ds-edit-product-btn").ClickAsync(new());

        await cut.Find("[role='dialog']").KeyDownAsync(Key.Escape);

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(0);
        var deactivateInvocation = module.VerifyInvoke("deactivateFocusTrap");
        await Assert.That(deactivateInvocation.Arguments[1] is true).IsTrue();
    }

    [Test]
    public async Task ConcurrentFavoriteTogglesDoNotCancelEachOther()
    {
        await using BunitContext context = new();
        DelayedToggleProductsService service = new();
        context.Services.AddSingleton<IProductsService>(service);

        var cut = context.Render<ProductsPage>();
        var firstTask = cut.Find("button[aria-label='Favorite Product One']").ClickAsync(new());
        var duplicateFirstTask = cut.Find("button[aria-label='Favorite Product One']").ClickAsync(new());
        var secondTask = cut.Find("button[aria-label='Favorite Product Two']").ClickAsync(new());

        await Assert.That(service.FirstCancelled).IsFalse();
        await Assert.That(service.SecondCancelled).IsFalse();
        await Assert.That(service.ProductOneCallCount).IsEqualTo(1);

        service.CompleteAll();
        await Task.WhenAll(firstTask, duplicateFirstTask, secondTask);

        await Assert.That(cut.Find("button[aria-label='Favorite Product One']").GetAttribute("aria-pressed")).IsEqualTo("true");
        await Assert.That(cut.Find("button[aria-label='Favorite Product Two']").GetAttribute("aria-pressed")).IsEqualTo("true");
    }

    [Test]
    public async Task ClickingGetStartedShowsStatusNotification()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();

        var cut = context.Render<ProductsPage>();
        await cut.Find(".ds-promo-cta").ClickAsync(new());

        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Promotion selected");
    }

    [Test]
    public async Task EditingProductRejectsNameShorterThanTwoCharactersAfterTrimming()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IProductsService, MockProductsService>();
        var module = context.JSInterop.SetupModule(EditProductModalModulePath);
        module.SetupVoid("activateFocusTrap", _ => true).SetVoidResult();
        module.SetupVoid("deactivateFocusTrap", _ => true).SetVoidResult();

        var cut = context.Render<ProductsPage>();
        await cut.Find(".ds-edit-product-btn").ClickAsync(new());

        await cut.Find("#edit-product-name").ChangeAsync(new() { Value = " a " });
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);
        await Assert.That(cut.Markup).Contains("Product name must be between 2 and 80 characters.");
    }

    [Test]
    public async Task UpdateFailureKeepsModalOpenAndShowsErrorAlert()
    {
        await using BunitContext context = new();
        context.Services.AddSingleton<IProductsService>(new FailingUpdateProductsService());
        var module = context.JSInterop.SetupModule(EditProductModalModulePath);
        module.SetupVoid("activateFocusTrap", _ => true).SetVoidResult();
        module.SetupVoid("deactivateFocusTrap", _ => true).SetVoidResult();
        module.SetupVoid("focusDialog", _ => true).SetVoidResult();
        module.SetupVoid("focusFirstInputOrDialog", _ => true).SetVoidResult();

        var cut = context.Render<ProductsPage>();
        await cut.Find(".ds-edit-product-btn").ClickAsync(new());
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.FindAll("[role='dialog']").Count).IsEqualTo(1);
        await Assert.That(cut.Find("[role='alert']").TextContent).Contains("Update failed");
    }

    private sealed class FailingUpdateProductsService : IProductsService
    {
        private readonly ProductItem _product = new(
            Id: "p-1",
            Name: "Product One",
            Category: "Cat",
            Price: 10m,
            Rating: 4,
            ReviewCount: 5,
            IsFavorite: false,
            Images: [new("Front", "bi-box", "blue")]);

        public Task<ProductsSnapshot> GetProductsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new ProductsSnapshot(
                PromoSlides: [new("Sep 1-10", "Promo", "Sub", "Go", "bi-star", "primary")],
                Products: [_product]));

        public Task<ProductItem> ToggleFavoriteAsync(string productId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ProductItem> UpdateProductAsync(ProductEditModel model, CancellationToken cancellationToken = default) =>
            throw new ArgumentException("Update failed", nameof(model));
    }

    private sealed class DelayedToggleProductsService : IProductsService
    {
        private readonly ProductItem _productOne = new(
            Id: "p-1",
            Name: "Product One",
            Category: "Cat",
            Price: 10m,
            Rating: 4,
            ReviewCount: 5,
            IsFavorite: false,
            Images: [new("Front", "bi-box", "blue")]);

        private readonly ProductItem _productTwo = new(
            Id: "p-2",
            Name: "Product Two",
            Category: "Cat",
            Price: 20m,
            Rating: 5,
            ReviewCount: 8,
            IsFavorite: false,
            Images: [new("Front", "bi-box", "teal")]);

        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private CancellationToken _firstToken;
        private CancellationToken _secondToken;

        private int _productOneCallCount;

        public int ProductOneCallCount => _productOneCallCount;
        public bool FirstCancelled => _firstToken.IsCancellationRequested;
        public bool SecondCancelled => _secondToken.IsCancellationRequested;

        public Task<ProductsSnapshot> GetProductsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new ProductsSnapshot(
                PromoSlides: [new("Sep 1-10", "Promo", "Sub", "Go", "bi-star", "primary")],
                Products: [_productOne, _productTwo]));

        public async Task<ProductItem> ToggleFavoriteAsync(string productId, CancellationToken cancellationToken = default)
        {
            if (string.Equals(productId, _productOne.Id, StringComparison.Ordinal))
            {
                Interlocked.Increment(ref _productOneCallCount);
                _firstToken = cancellationToken;
                await _gate.Task.WaitAsync(cancellationToken);
                return _productOne with { IsFavorite = true };
            }

            _secondToken = cancellationToken;
            await _gate.Task.WaitAsync(cancellationToken);
            return _productTwo with { IsFavorite = true };
        }

        public Task<ProductItem> UpdateProductAsync(ProductEditModel model, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void CompleteAll() => _gate.TrySetResult();
    }
}
