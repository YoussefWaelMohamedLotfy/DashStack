using DashStack.Blazor.Features.ToDo.Models;
using DashStack.Blazor.Features.ToDo.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.ToDo.TodoList;

public partial class TodoPage : IDisposable
{
    private readonly CancellationTokenSource _disposeCts = new();
    private readonly CancellationToken _disposeToken;
    private CancellationTokenSource? _loadCts;
    private int _disposed;
    private string _newTaskTitle = string.Empty;

    public TodoPage()
    {
        _disposeToken = _disposeCts.Token;
    }

    [Inject]
    private ITodoService TodoService { get; set; } = default!;

    private IReadOnlyList<TodoItem>? Items { get; set; }
    private bool IsAdding { get; set; }
    private bool IsSubmitting { get; set; }

    private string NewTaskTitle
    {
        get => _newTaskTitle;
        set
        {
            _newTaskTitle = value;
            if (!string.IsNullOrWhiteSpace(value))
            {
                ValidationMessage = null;
            }
        }
    }

    private string? ValidationMessage { get; set; }

    private bool HasValidationError => !string.IsNullOrEmpty(ValidationMessage);
    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    protected override async Task OnInitializedAsync() => await LoadTodosAsync();

    private async Task LoadTodosAsync()
    {
        if (IsDisposed)
        {
            return;
        }

        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            try
            {
                await previousCts.CancelAsync();
            }
            finally
            {
                previousCts.Dispose();
            }
        }

        if (IsDisposed)
        {
            if (ReferenceEquals(Interlocked.CompareExchange(ref _loadCts, null, cts), cts))
            {
                cts.Dispose();
            }

            return;
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var items = await TodoService.GetTodosAsync(token);
            if (!token.IsCancellationRequested && !IsDisposed)
            {
                Items = items;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || IsDisposed)
        {
            // Superseded by a newer load or component disposal.
        }
    }

    private void ToggleAddForm()
    {
        IsAdding = !IsAdding;
        if (!IsAdding)
        {
            NewTaskTitle = string.Empty;
            ValidationMessage = null;
        }
    }

    private void CancelAdd()
    {
        IsAdding = false;
        NewTaskTitle = string.Empty;
        ValidationMessage = null;
    }

    private async Task AddTaskAsync()
    {
        if (IsSubmitting || IsDisposed)
        {
            return;
        }

        var trimmed = NewTaskTitle.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            ValidationMessage = "Please enter a task name.";
            return;
        }

        ValidationMessage = null;
        IsSubmitting = true;
        try
        {
            if (!await RunMutationAsync(token => TodoService.AddTodoAsync(trimmed, token)))
            {
                return;
            }

            NewTaskTitle = string.Empty;
            IsAdding = false;
            await LoadTodosAsync();
        }
        finally
        {
            IsSubmitting = false;
        }
    }

    private async Task ToggleCompleteAsync(Guid id)
    {
        if (await RunMutationAsync(token => TodoService.ToggleCompleteAsync(id, token)))
        {
            await LoadTodosAsync();
        }
    }

    private async Task ToggleImportantAsync(Guid id)
    {
        if (await RunMutationAsync(token => TodoService.ToggleImportantAsync(id, token)))
        {
            await LoadTodosAsync();
        }
    }

    private async Task DeleteAsync(Guid id)
    {
        if (await RunMutationAsync(token => TodoService.DeleteTodoAsync(id, token)))
        {
            await LoadTodosAsync();
        }
    }

    private async Task<bool> RunMutationAsync(Func<CancellationToken, Task> mutation)
    {
        if (IsDisposed)
        {
            return false;
        }

        try
        {
            await mutation(_disposeToken);
            return !IsDisposed;
        }
        catch (OperationCanceledException) when (_disposeToken.IsCancellationRequested)
        {
            return false;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        if (loadCts is not null)
        {
            loadCts.Cancel();
            loadCts.Dispose();
        }

        _disposeCts.Cancel();
        _disposeCts.Dispose();
    }
}
