using DashStack.Blazor.Features.ToDo.Models;

namespace DashStack.Blazor.Features.ToDo.Services;

public interface ITodoService
{
    Task<IReadOnlyList<TodoItem>> GetTodosAsync(CancellationToken cancellationToken = default);

    Task<TodoItem> AddTodoAsync(string title, CancellationToken cancellationToken = default);

    Task<TodoItem?> ToggleCompleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TodoItem?> ToggleImportantAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> DeleteTodoAsync(Guid id, CancellationToken cancellationToken = default);
}
