using Bunit;

using DashStack.Blazor.Features.Table.Models;
using DashStack.Blazor.Features.Table.Overview;
using DashStack.Blazor.Features.Table.Services;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class TablePageTests
{
    [Test]
    public async Task LoadsOrderListAndProductStockSectionsOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITableShowcaseService, MockTableShowcaseService>();

        var cut = context.Render<TablePage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("Table");
        await Assert.That(cut.FindAll("section").Count).IsEqualTo(2);
        await Assert.That(cut.Markup).Contains("Order List");
        await Assert.That(cut.Markup).Contains("Product Stock");
        await Assert.That(cut.Markup).Contains("Christine Brooks");
        await Assert.That(cut.Markup).Contains("Apple Watch Series 4");
    }

    [Test]
    public async Task ConfirmingProductDeleteRemovesRowAndDisplaysFeedback()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITableShowcaseService, MockTableShowcaseService>();

        var cut = context.Render<TablePage>();

        await cut.Find("button[aria-label='Delete Apple Watch Series 4']").ClickAsync();
        await cut.Find("button[aria-label='Confirm delete Apple Watch Series 4']").ClickAsync();

        await Assert.That(cut.Find("[role='status']").TextContent).Contains("Deleted \"Apple Watch Series 4\"");
        await Assert.That(cut.FindAll("button[aria-label='Delete Apple Watch Series 4']").Count).IsEqualTo(0);
    }

    [Test]
    public async Task DisposingDuringInFlightDeleteCancelsMutationGracefully()
    {
        await using BunitContext context = new();
        var service = new BlockingDeleteTableShowcaseService();
        context.Services.AddSingleton<ITableShowcaseService>(service);

        var cut = context.Render<TablePage>();
        await cut.Find("button[aria-label='Delete Test Product']").ClickAsync();
        var confirmTask = cut.Find("button[aria-label='Confirm delete Test Product']").ClickAsync();

        await service.DeleteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cut.Instance.Dispose();
        await confirmTask;

        await Assert.That(service.DeleteTokenWasCancelled).IsTrue();
    }

    private sealed class BlockingDeleteTableShowcaseService : ITableShowcaseService
    {
        public TaskCompletionSource DeleteStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool DeleteTokenWasCancelled { get; private set; }

        public Task<TableShowcaseSnapshot> GetTableDataAsync(CancellationToken cancellationToken = default)
        {
            TableShowcaseSnapshot snapshot = new(
                [],
                [
                    new("PRD-1", "Test Product", "bi-box", "Category", 10m, 1, [new("Black", "#000000")]),
                ]);
            return Task.FromResult(snapshot);
        }

        public async Task<bool> DeleteProductAsync(string productId, CancellationToken cancellationToken = default)
        {
            DeleteStarted.TrySetResult();
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return true;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                DeleteTokenWasCancelled = true;
                throw;
            }
        }

        public Task<bool> UpdateProductAsync(
            string productId,
            string productName,
            decimal price,
            int pieces,
            CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}
