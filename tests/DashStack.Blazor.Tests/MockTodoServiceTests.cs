using DashStack.Blazor.Features.ToDo.Services;

using TUnit.Assertions.Enums;

namespace DashStack.Blazor.Tests;

public sealed class MockTodoServiceTests
{
    [Test]
    public async Task GetTodosAsyncReturnsSeededTasksInOrder()
    {
        MockTodoService service = new();

        var todos = await service.GetTodosAsync();

        await Assert.That(todos.Select(t => t.Title)).IsEquivalentTo(
            [
                "Meeting with CEO",
                "Pick up kids from school",
                "Shopping with Brother",
                "Going to Dia's School",
                "Check design files",
                "Update File",
            ],
            CollectionOrdering.Matching);
    }

    [Test]
    public async Task AddTodoAsyncTrimsTitleAndPrependsItem()
    {
        MockTodoService service = new();

        var created = await service.AddTodoAsync("  Review quarterly metrics  ");
        var todos = await service.GetTodosAsync();

        await Assert.That(created.Title).IsEqualTo("Review quarterly metrics");
        await Assert.That(created.IsCompleted).IsFalse();
        await Assert.That(created.IsImportant).IsFalse();
        await Assert.That(todos[0]).IsEqualTo(created);
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public async Task AddTodoAsyncThrowsForBlankTitle(string title)
    {
        MockTodoService service = new();

        await Assert.That(() => service.AddTodoAsync(title))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task ToggleCompleteAsyncFlipsCompletionState()
    {
        MockTodoService service = new();
        var initial = (await service.GetTodosAsync())[0];

        var updated = await service.ToggleCompleteAsync(initial.Id);

        await Assert.That(updated).IsNotNull();
        await Assert.That(updated!.IsCompleted).IsEqualTo(!initial.IsCompleted);
    }

    [Test]
    public async Task ToggleImportantAsyncFlipsImportanceState()
    {
        MockTodoService service = new();
        var initial = (await service.GetTodosAsync())[0];

        var updated = await service.ToggleImportantAsync(initial.Id);

        await Assert.That(updated).IsNotNull();
        await Assert.That(updated!.IsImportant).IsEqualTo(!initial.IsImportant);
    }

    [Test]
    public async Task ToggleAndDeleteReturnNotFoundForUnknownId()
    {
        MockTodoService service = new();
        var unknownId = Guid.NewGuid();

        var completed = await service.ToggleCompleteAsync(unknownId);
        var important = await service.ToggleImportantAsync(unknownId);
        var deleted = await service.DeleteTodoAsync(unknownId);

        await Assert.That(completed).IsNull();
        await Assert.That(important).IsNull();
        await Assert.That(deleted).IsFalse();
    }

    [Test]
    public async Task DeleteTodoAsyncRemovesExistingItem()
    {
        MockTodoService service = new();
        var initial = (await service.GetTodosAsync())[0];

        var deleted = await service.DeleteTodoAsync(initial.Id);
        var remaining = await service.GetTodosAsync();

        await Assert.That(deleted).IsTrue();
        await Assert.That(remaining.Any(x => x.Id == initial.Id)).IsFalse();
    }

    [Test]
    public async Task GetTodosAsyncHonorsCancelledToken()
    {
        MockTodoService service = new();
        using CancellationTokenSource cts = new();
        await cts.CancelAsync();

        await Assert.That(() => service.GetTodosAsync(cts.Token))
            .Throws<OperationCanceledException>();
    }
}
