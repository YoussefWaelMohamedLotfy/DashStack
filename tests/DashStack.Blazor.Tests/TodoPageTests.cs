using Bunit;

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

        await Assert.That(cut.Find("form#ds-todo-add-form")).IsNotNull();

        await cut.Find("form#ds-todo-add-form").SubmitAsync();
        await Assert.That(cut.Find("#ds-new-task-error").TextContent.Trim()).IsEqualTo("Please enter a task name.");

        await cut.Find("#ds-new-task-input").InputAsync(new() { Value = "Prepare sprint demo" });
        await cut.Find("form#ds-todo-add-form").SubmitAsync();

        await Assert.That(cut.FindAll("form#ds-todo-add-form").Count).IsEqualTo(0);
        await Assert.That(cut.FindAll("article.ds-todo-card").Count).IsEqualTo(7);
        await Assert.That(cut.Find("label.ds-todo-title").TextContent).IsEqualTo("Prepare sprint demo");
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
}
