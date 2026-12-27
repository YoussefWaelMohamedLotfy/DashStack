using Bunit;

using DashStack.Blazor.Features.ToDo.Models;
using DashStack.Blazor.Features.ToDo.Services;
using DashStack.Blazor.Features.ToDo.TodoList;

using Microsoft.Extensions.DependencyInjection;

namespace DashStack.Blazor.Tests;

public sealed class TodoPageTests
{
    [Test]
    public async Task LoadsSeededTasksOnInitialization()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITodoService, MockTodoService>();

        var cut = context.Render<TodoPage>();

        await Assert.That(cut.Find("h1").TextContent).IsEqualTo("To-Do List");
        await Assert.That(cut.Find("button.ds-todo-add-btn").HasAttribute("aria-controls")).IsFalse();
        await Assert.That(cut.FindAll("article.ds-todo-card").Count).IsEqualTo(6);
        await Assert.That(cut.Markup).Contains("Meeting with CEO");
        await Assert.That(cut.Markup).Contains("Update File");
    }

    [Test]
    public async Task AddNewTaskFormValidatesAndAddsTask()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITodoService, MockTodoService>();

        var cut = context.Render<TodoPage>();
        await cut.Find("button.ds-todo-add-btn").ClickAsync();

        await Assert.That(cut.Find("button.ds-todo-add-btn").GetAttribute("aria-controls")).IsEqualTo("ds-todo-add-form");
        await Assert.That(cut.Find("form#ds-todo-add-form")).IsNotNull();

        await cut.Find("form#ds-todo-add-form").SubmitAsync();
        await Assert.That(cut.Find("#ds-new-task-error").TextContent.Trim()).IsEqualTo("Please enter a task name.");

        await cut.Find("#ds-new-task-input").InputAsync(new() { Value = "   " });
        await Assert.That(cut.FindAll("#ds-new-task-error").Count).IsEqualTo(1);

        await cut.Find("#ds-new-task-input").InputAsync(new() { Value = "Prepare sprint demo" });
        await Assert.That(cut.FindAll("#ds-new-task-error").Count).IsEqualTo(0);

        await cut.Find("form#ds-todo-add-form").SubmitAsync();

        await Assert.That(cut.FindAll("form#ds-todo-add-form").Count).IsEqualTo(0);
        await Assert.That(cut.Find("button.ds-todo-add-btn").HasAttribute("aria-controls")).IsFalse();
        await Assert.That(cut.FindAll("article.ds-todo-card").Count).IsEqualTo(7);
        await Assert.That(cut.Find("label.ds-todo-title").TextContent).IsEqualTo("Prepare sprint demo");
    }

    [Test]
    public async Task CancelAndToggleClearInputAndValidationMessage()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITodoService, MockTodoService>();

        var cut = context.Render<TodoPage>();

        await cut.Find("button.ds-todo-add-btn").ClickAsync();
        await cut.Find("form#ds-todo-add-form").SubmitAsync();
        await Assert.That(cut.FindAll("#ds-new-task-error").Count).IsEqualTo(1);

        await cut.Find("button.ds-todo-cancel-btn").ClickAsync();
        await Assert.That(cut.FindAll("form#ds-todo-add-form").Count).IsEqualTo(0);

        await cut.Find("button.ds-todo-add-btn").ClickAsync();
        await Assert.That(cut.Find("#ds-new-task-input").GetAttribute("value")).IsEqualTo(string.Empty);
        await Assert.That(cut.FindAll("#ds-new-task-error").Count).IsEqualTo(0);

        await cut.Find("form#ds-todo-add-form").SubmitAsync();
        await Assert.That(cut.FindAll("#ds-new-task-error").Count).IsEqualTo(1);

        await cut.Find("button.ds-todo-add-btn").ClickAsync();
        await Assert.That(cut.FindAll("form#ds-todo-add-form").Count).IsEqualTo(0);

        await cut.Find("button.ds-todo-add-btn").ClickAsync();
        await Assert.That(cut.Find("#ds-new-task-input").GetAttribute("value")).IsEqualTo(string.Empty);
        await Assert.That(cut.FindAll("#ds-new-task-error").Count).IsEqualTo(0);
    }

    [Test]
    public async Task CanToggleImportantCompleteAndDeleteTask()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITodoService, MockTodoService>();

        var cut = context.Render<TodoPage>();

        await cut.Find("button.ds-todo-star-btn").ClickAsync();
        await Assert.That(cut.Find("article.ds-todo-card").ClassList.Contains("ds-todo-card-important")).IsTrue();

        await cut.Find("input[type='checkbox']").ChangeAsync(new() { Value = true });
        await Assert.That(cut.Find("label.ds-todo-title").ClassList.Contains("ds-todo-title-completed")).IsTrue();

        await cut.Find("button.ds-todo-delete-btn").ClickAsync();
        await Assert.That(cut.FindAll("article.ds-todo-card").Count).IsEqualTo(5);
        await Assert.That(cut.Markup).DoesNotContain("Meeting with CEO");
    }

    [Test]
    public async Task DeletingAllTasksRendersEmptyStateMessage()
    {
        await using BunitContext context = new();
        context.Services.AddScoped<ITodoService, MockTodoService>();

        var cut = context.Render<TodoPage>();

        while (cut.FindAll("button.ds-todo-delete-btn").Count > 0)
        {
            await cut.Find("button.ds-todo-delete-btn").ClickAsync();
        }

        await Assert.That(cut.FindAll("article.ds-todo-card").Count).IsEqualTo(0);
        await Assert.That(cut.Find(".ds-todo-empty").TextContent).Contains("No tasks yet.");
    }

    [Test]
    public async Task SaveButtonIsDisabledWhileAddTaskIsInFlight()
    {
        await using BunitContext context = new();
        var service = new DeferredTodoService();
        context.Services.AddSingleton<ITodoService>(service);

        var cut = context.Render<TodoPage>();
        await cut.Find("button.ds-todo-add-btn").ClickAsync();
        await cut.Find("#ds-new-task-input").InputAsync(new() { Value = "Async task" });

        var form = cut.Find("form#ds-todo-add-form");
        var firstSubmit = form.SubmitAsync();
        await service.AddStarted.Task;

        await Assert.That(cut.Find("button.ds-todo-save-btn").HasAttribute("disabled")).IsTrue();

        await form.SubmitAsync();
        await Assert.That(service.AddCallCount).IsEqualTo(1);

        service.CompleteAdd(new TodoItem(Guid.NewGuid(), "Async task", IsCompleted: false, IsImportant: false));
        await firstSubmit;

        await Assert.That(cut.FindAll("form#ds-todo-add-form").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll("article.ds-todo-card").Count).IsEqualTo(1);
    }

    [Test]
    public async Task DisposingDuringInFlightMutationCancelsTokenAndSkipsReload()
    {
        await using BunitContext context = new();
        var service = new DeferredTodoService();
        context.Services.AddSingleton<ITodoService>(service);

        var cut = context.Render<TodoPage>();
        var getCallsBeforeDispose = service.GetCallCount;

        await cut.Find("button.ds-todo-add-btn").ClickAsync();
        await cut.Find("#ds-new-task-input").InputAsync(new() { Value = "Canceled task" });

        var submitTask = cut.Find("form#ds-todo-add-form").SubmitAsync();
        await service.AddStarted.Task;

        cut.Instance.Dispose();

        await Assert.That(service.LastAddToken.IsCancellationRequested).IsTrue();

        service.CancelAdd();
        await submitTask;

        await Assert.That(service.GetCallCount).IsEqualTo(getCallsBeforeDispose);
    }

    [Test]
    public async Task DisposingBeforeMutationCompletesSkipsPostAwaitReload()
    {
        await using BunitContext context = new();
        var service = new DeferredTodoService();
        context.Services.AddSingleton<ITodoService>(service);

        var cut = context.Render<TodoPage>();
        var getCallsBeforeDispose = service.GetCallCount;

        await cut.Find("button.ds-todo-add-btn").ClickAsync();
        await cut.Find("#ds-new-task-input").InputAsync(new() { Value = "Late task" });

        var submitTask = cut.Find("form#ds-todo-add-form").SubmitAsync();
        await service.AddStarted.Task;

        cut.Instance.Dispose();

        service.CompleteAdd(new TodoItem(Guid.NewGuid(), "Late task", IsCompleted: false, IsImportant: false));
        await submitTask;

        await Assert.That(service.GetCallCount).IsEqualTo(getCallsBeforeDispose);
    }

    private sealed class DeferredTodoService : ITodoService
    {
        private readonly List<TodoItem> _items = [];
        private readonly TaskCompletionSource<TodoItem> _addTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource AddStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken LastAddToken { get; private set; }
        public int AddCallCount { get; private set; }
        public int GetCallCount { get; private set; }

        public Task<IReadOnlyList<TodoItem>> GetTodosAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            GetCallCount++;
            IReadOnlyList<TodoItem> snapshot = [.. _items];
            return Task.FromResult(snapshot);
        }

        public Task<TodoItem> AddTodoAsync(string title, CancellationToken cancellationToken = default)
        {
            AddCallCount++;
            LastAddToken = cancellationToken;
            AddStarted.TrySetResult();
            return _addTcs.Task;
        }

        public void CompleteAdd(TodoItem item)
        {
            _items.Insert(0, item);
            _addTcs.TrySetResult(item);
        }

        public void CancelAdd() => _addTcs.TrySetCanceled(LastAddToken);

        public Task<TodoItem?> ToggleCompleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<TodoItem?>(null);

        public Task<TodoItem?> ToggleImportantAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<TodoItem?>(null);

        public Task<bool> DeleteTodoAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }
}
