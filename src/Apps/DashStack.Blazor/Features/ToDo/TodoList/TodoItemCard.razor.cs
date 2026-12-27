using DashStack.Blazor.Features.ToDo.Models;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.ToDo.TodoList;

public partial class TodoItemCard
{
    [Parameter, EditorRequired]
    public TodoItem Item { get; set; } = default!;

    [Parameter]
    public EventCallback<Guid> OnToggleComplete { get; set; }

    [Parameter]
    public EventCallback<Guid> OnToggleImportant { get; set; }

    [Parameter]
    public EventCallback<Guid> OnDelete { get; set; }

    private string CheckboxId => $"todo-checkbox-{Item.Id:N}";

    private string CardCssClass => Item.IsImportant
        ? "ds-card ds-todo-card ds-todo-card-important"
        : "ds-card ds-todo-card";

    private string TitleCssClass => Item.IsCompleted
        ? "ds-todo-title ds-todo-title-completed"
        : "ds-todo-title";

    private string StarButtonCssClass => Item.IsImportant
        ? "ds-todo-icon-btn ds-todo-star-btn ds-todo-star-active"
        : "ds-todo-icon-btn ds-todo-star-btn";

    private string StarIconClass => Item.IsImportant
        ? "bi bi-star-fill"
        : "bi bi-star";

    private string CompleteAriaLabel => Item.IsCompleted
        ? $"Mark \"{Item.Title}\" as incomplete"
        : $"Mark \"{Item.Title}\" as complete";

    private string ImportantAriaLabel => Item.IsImportant
        ? $"Remove important status from \"{Item.Title}\""
        : $"Mark \"{Item.Title}\" as important";

    private string DeleteAriaLabel => $"Delete \"{Item.Title}\"";

    private Task HandleToggleCompleteAsync() => OnToggleComplete.InvokeAsync(Item.Id);

    private Task HandleToggleImportantAsync() => OnToggleImportant.InvokeAsync(Item.Id);

    private Task HandleDeleteAsync() => OnDelete.InvokeAsync(Item.Id);
}
