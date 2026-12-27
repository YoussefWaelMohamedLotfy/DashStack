namespace DashStack.Blazor.Features.ToDo.Models;

public sealed record TodoItem(
    Guid Id,
    string Title,
    bool IsCompleted,
    bool IsImportant);
