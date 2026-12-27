using DashStack.Blazor.Features.ToDo.Models;

namespace DashStack.Blazor.Features.ToDo.Services;

public sealed class MockTodoService : ITodoService
{
    private readonly Lock _sync = new();
    private readonly List<TodoItem> _items =
    [
        new(Guid.Parse("11111111-1111-1111-1111-111111111101"), "Meeting with CEO", false, false),
        new(Guid.Parse("11111111-1111-1111-1111-111111111102"), "Pick up kids from school", false, true),
        new(Guid.Parse("11111111-1111-1111-1111-111111111103"), "Shopping with Brother", false, false),
        new(Guid.Parse("11111111-1111-1111-1111-111111111104"), "Going to Dia's School", false, false),
        new(Guid.Parse("11111111-1111-1111-1111-111111111105"), "Check design files", false, true),
        new(Guid.Parse("11111111-1111-1111-1111-111111111106"), "Update File", true, false),
    ];

    public Task<IReadOnlyList<TodoItem>> GetTodosAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            IReadOnlyList<TodoItem> snapshot = [.. _items];
            return Task.FromResult(snapshot);
        }
    }

    public Task<TodoItem> AddTodoAsync(string title, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var trimmedTitle = title.Trim();
        var item = new TodoItem(Guid.NewGuid(), trimmedTitle, IsCompleted: false, IsImportant: false);

        lock (_sync)
        {
            _items.Insert(0, item);
        }

        return Task.FromResult(item);
    }

    public Task<TodoItem?> ToggleCompleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var index = _items.FindIndex(x => x.Id == id);
            if (index < 0)
            {
                return Task.FromResult<TodoItem?>(null);
            }

            var updated = _items[index] with { IsCompleted = !_items[index].IsCompleted };
            _items[index] = updated;
            return Task.FromResult<TodoItem?>(updated);
        }
    }

    public Task<TodoItem?> ToggleImportantAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var index = _items.FindIndex(x => x.Id == id);
            if (index < 0)
            {
                return Task.FromResult<TodoItem?>(null);
            }

            var updated = _items[index] with { IsImportant = !_items[index].IsImportant };
            _items[index] = updated;
            return Task.FromResult<TodoItem?>(updated);
        }
    }

    public Task<bool> DeleteTodoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var index = _items.FindIndex(x => x.Id == id);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            _items.RemoveAt(index);
            return Task.FromResult(true);
        }
    }
}
