using Bunit;

using DashStack.Blazor.Features.ProductStock;
using DashStack.Blazor.Features.ProductStock.Models;
using DashStack.Blazor.Features.ProductStock.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class ProductStockPageTests
{
    [Test]
    public async Task LoadsFirstPageWithSummaryAndNineRows()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Product Stock");
        await Assert.That(cut.FindAll("tbody tr").Count).IsEqualTo(9);
        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 1-09 of 78");
        await Assert.That(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled")).IsTrue();
        await Assert.That(cut.Find("button[aria-label='Next page']").HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task SearchFiltersDisplayedRows()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("input[aria-label='Search product or category']").InputAsync(new() { Value = "Camera" });

        await Assert.That(cut.Markup).Contains("Camera");
        await Assert.That(cut.FindAll("tbody tr").Count).IsGreaterThan(0);
        await Assert.That(cut.Markup).DoesNotContain("MacBook Pro 14\"");
    }

    [Test]
    public async Task SearchWithNoMatchesShowsEmptyState()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("input[aria-label='Search product or category']").InputAsync(new() { Value = "NonExistentProductXYZ" });

        await Assert.That(cut.Markup).Contains("No products match your search.");
        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 0 of 0");
    }

    [Test]
    public async Task PaginationMovesBetweenPages()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Next page']").ClickAsync();

        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 10-18 of 78");
        await Assert.That(cut.Find("button[aria-label='Previous page']").HasAttribute("disabled")).IsFalse();

        await cut.Find("button[aria-label='Previous page']").ClickAsync();

        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 1-09 of 78");
    }

    [Test]
    public async Task EditModalUpdatesStockItem()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("#stock-edit-name").ChangeAsync(new() { Value = "Apple Watch Ultra 2" });
        await cut.Find("#stock-edit-piece").ChangeAsync(new() { Value = "120" });
        await cut.Find("form").SubmitAsync();

        var updatedRow = cut.FindAll("tbody tr")
            .Single(row => row.QuerySelector(".ds-stock-name")?.TextContent == "Apple Watch Ultra 2");
        await Assert.That(updatedRow.QuerySelectorAll("td")[4].TextContent).IsEqualTo("120");
    }

    [Test]
    public async Task EditModalShowsErrorWhenUpdateReturnsNull()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IStockService>(_ => new StubStockService());

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("form").SubmitAsync();

        await Assert.That(cut.Find("div[role='dialog']").TextContent).Contains("could not be found");
        await Assert.That(cut.Find("button.ds-stock-btn-primary").HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task EditModalClosesOnEscapeKey()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        await cut.Find("div[role='dialog']").KeyDownAsync(Key.Escape);

        await Assert.That(cut.FindAll("div[role='dialog']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task DeleteModalUsesAlertDialogAndRemovesRowAndUpdatesSummary()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        await Assert.That(cut.Find("div[role='alertdialog']").GetAttribute("aria-modal")).IsEqualTo("true");

        await cut.Find("button.ds-stock-btn-danger").ClickAsync();

        await Assert.That(cut.Find(".ds-stock-summary").TextContent).IsEqualTo("Showing 1-09 of 77");
        await Assert.That(cut.Markup).DoesNotContain(">Apple Watch Series 4<");
    }

    [Test]
    public async Task DeleteModalStaysOpenAndShowsErrorWhenDeleteReturnsFalse()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IStockService>(_ => new StubStockService());

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        await cut.Find("button.ds-stock-btn-danger").ClickAsync();

        await Assert.That(cut.Find("div[role='alertdialog']").TextContent).Contains("could not be deleted");
        await Assert.That(cut.Find("button.ds-stock-btn-danger").HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task DeleteModalClosesOnEscapeKey()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddScoped<IStockService, MockStockService>();

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        await cut.Find("div[role='alertdialog']").KeyDownAsync(Key.Escape);

        await Assert.That(cut.FindAll("div[role='alertdialog']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task EditModalDisablesActionsWhileSaveIsInFlightAndCancelsOnDispose()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        PendingStockService pendingService = new();
        context.Services.AddScoped<IStockService>(_ => pendingService);

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Edit Apple Watch Series 4']").ClickAsync();
        var submitTask = cut.Find("form").SubmitAsync();
        try
        {
            await pendingService.UpdateStarted.Task;
            await Assert.That(cut.Find("button.ds-stock-btn-primary").HasAttribute("disabled")).IsTrue();
            await Assert.That(cut.Find("button.ds-stock-btn-primary").TextContent.Trim()).IsEqualTo("Saving...");
            await Assert.That(cut.Find("button.ds-stock-btn-secondary").HasAttribute("disabled")).IsTrue();
            await Assert.That(cut.Find("button[aria-label='Close edit modal']").HasAttribute("disabled")).IsTrue();

            await cut.Find("div[role='dialog']").KeyDownAsync(Key.Escape);
            await Assert.That(cut.FindAll("div[role='dialog']").Count).IsEqualTo(1);

            await context.DisposeComponentsAsync();
            await Assert.That(pendingService.ObservedUpdateToken.IsCancellationRequested).IsTrue();
        }
        finally
        {
            pendingService.CompleteUpdate(null);
            await submitTask;
        }
    }

    [Test]
    public async Task DeleteModalStaysOpenAndDisablesActionsWhileDeleteIsInFlightAndCancelsOnDispose()
    {
        await using BunitContext context = new();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        PendingStockService pendingService = new();
        context.Services.AddScoped<IStockService>(_ => pendingService);

        var cut = context.Render<ProductStockPage>();

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        var deleteTask = cut.Find("button.ds-stock-btn-danger").ClickAsync();
        try
        {
            await pendingService.DeleteStarted.Task;
            await Assert.That(cut.FindAll("div[role='alertdialog']").Count).IsEqualTo(1);
            await Assert.That(cut.Find("button.ds-stock-btn-danger").HasAttribute("disabled")).IsTrue();
            await Assert.That(cut.Find("button.ds-stock-btn-danger").TextContent.Trim()).IsEqualTo("Deleting...");
            await Assert.That(cut.Find("button.ds-stock-btn-secondary").HasAttribute("disabled")).IsTrue();
            await Assert.That(cut.Find("button[aria-label='Close delete confirmation']").HasAttribute("disabled")).IsTrue();

            await cut.Find("div[role='alertdialog']").KeyDownAsync(Key.Escape);
            await Assert.That(cut.FindAll("div[role='alertdialog']").Count).IsEqualTo(1);

            await context.DisposeComponentsAsync();
            await Assert.That(pendingService.ObservedDeleteToken.IsCancellationRequested).IsTrue();
        }
        finally
        {
            pendingService.CompleteDelete(false);
            await deleteTask;
        }
    }

    private sealed class StubStockService : IStockService
    {
        private static readonly StockItem SampleItem = new(
            Id: 1,
            ProductName: "Apple Watch Series 4",
            Category: "Digital Product",
            Price: 690.00m,
            Piece: 63,
            IconClass: "bi-smartwatch",
            AvailableColors: []);

        public Task<StockPageResult> GetStockAsync(
            string? searchQuery,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new StockPageResult([SampleItem], TotalCount: 1, Page: 1, PageSize: pageSize));

        public Task<StockItem?> UpdateStockAsync(
            StockItemUpdate update,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<StockItem?>(null);

        public Task<bool> DeleteStockAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class PendingStockService : IStockService
    {
        private static readonly StockItem SampleItem = new(
            Id: 1,
            ProductName: "Apple Watch Series 4",
            Category: "Digital Product",
            Price: 690.00m,
            Piece: 63,
            IconClass: "bi-smartwatch",
            AvailableColors: []);

        private readonly TaskCompletionSource<StockItem?> _updateTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _deleteTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource UpdateStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource DeleteStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken ObservedUpdateToken { get; private set; }
        public CancellationToken ObservedDeleteToken { get; private set; }

        public void CompleteUpdate(StockItem? item) => _updateTcs.TrySetResult(item);
        public void CompleteDelete(bool deleted) => _deleteTcs.TrySetResult(deleted);

        public Task<StockPageResult> GetStockAsync(
            string? searchQuery,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new StockPageResult([SampleItem], TotalCount: 1, Page: 1, PageSize: pageSize));

        public Task<StockItem?> UpdateStockAsync(
            StockItemUpdate update,
            CancellationToken cancellationToken = default)
        {
            ObservedUpdateToken = cancellationToken;
            UpdateStarted.TrySetResult();
            return _updateTcs.Task;
        }

        public Task<bool> DeleteStockAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            ObservedDeleteToken = cancellationToken;
            DeleteStarted.TrySetResult();
            return _deleteTcs.Task;
        }
    }
}
