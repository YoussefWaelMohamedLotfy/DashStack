using Bunit;

using DashStack.Blazor.Features.ToDo.Models;
using DashStack.Blazor.Features.ToDo.TodoList;

namespace DashStack.Blazor.Tests;

public sealed class TodoItemCardTests
{
    [Test]
    public async Task RendersStandardTaskWithAccessibleControls()
    {
        await using BunitContext context = new();
        var item = new TodoItem(Guid.NewGuid(), "Check design files", IsCompleted: false, IsImportant: false);

        var cut = context.Render<TodoItemCard>(parameters => parameters
            .Add(p => p.Item, item));

        var card = cut.Find("article.ds-todo-card");
        await Assert.That(card.ClassList.Contains("ds-todo-card-important")).IsFalse();
        await Assert.That(cut.Find("label.ds-todo-title").TextContent).IsEqualTo("Check design files");
        await Assert.That(cut.Find("input[type='checkbox']").HasAttribute("checked")).IsFalse();
        await Assert.That(cut.Find("input[type='checkbox']").HasAttribute("aria-label")).IsFalse();
        await Assert.That(cut.Find("button.ds-todo-star-btn").GetAttribute("aria-pressed")).IsEqualTo("false");
        await Assert.That(cut.Find("button.ds-todo-star-btn i").ClassList.Contains("bi-star")).IsTrue();
    }

    [Test]
    public async Task RendersImportantAndCompletedClassesCorrectly()
    {
        await using BunitContext context = new();
        var item = new TodoItem(Guid.NewGuid(), "Update File", IsCompleted: true, IsImportant: true);

        var cut = context.Render<TodoItemCard>(parameters => parameters
            .Add(p => p.Item, item));

        await Assert.That(cut.Find("article.ds-todo-card").ClassList.Contains("ds-todo-card-important")).IsTrue();
        await Assert.That(cut.Find("label.ds-todo-title").ClassList.Contains("ds-todo-title-completed")).IsTrue();
        await Assert.That(cut.Find("button.ds-todo-star-btn").ClassList.Contains("ds-todo-star-active")).IsTrue();
        await Assert.That(cut.Find("button.ds-todo-star-btn i").ClassList.Contains("bi-star-fill")).IsTrue();
    }

    [Test]
    public async Task InvokesCallbacksForCompleteImportantAndDelete()
    {
        await using BunitContext context = new();
        var item = new TodoItem(Guid.NewGuid(), "Meeting with CEO", IsCompleted: false, IsImportant: false);
        Guid? completedId = null;
        Guid? importantId = null;
        Guid? deletedId = null;

        var cut = context.Render<TodoItemCard>(parameters => parameters
            .Add(p => p.Item, item)
            .Add(p => p.OnToggleComplete, id => completedId = id)
            .Add(p => p.OnToggleImportant, id => importantId = id)
            .Add(p => p.OnDelete, id => deletedId = id));

        await cut.Find("input[type='checkbox']").ChangeAsync(new() { Value = true });
        await cut.Find("button.ds-todo-star-btn").ClickAsync();
        await cut.Find("button.ds-todo-delete-btn").ClickAsync();

        await Assert.That(completedId).IsEqualTo(item.Id);
        await Assert.That(importantId).IsEqualTo(item.Id);
        await Assert.That(deletedId).IsEqualTo(item.Id);
    }
}
