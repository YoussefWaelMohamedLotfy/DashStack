using DashStack.Blazor.Features.ToDo.Models;
using DashStack.Blazor.Features.ToDo.Services;

using Microsoft.AspNetCore.Components;

namespace DashStack.Blazor.Features.ToDo.TodoList;

public partial class TodoPage : IDisposable
{
    private CancellationTokenSource? _loadCts;

    [Inject]
    private ITodoService TodoService { get; set; } = default!;

    private IReadOnlyList<TodoItem>? Items { get; set; }
    private bool IsAdding { get; set; }
    private string NewTaskTitle { get; set; } = string.Empty;
    private string? ValidationMessage { get; set; }

    private bool HasValidationError => !string.IsNullOrEmpty(ValidationMessage);

    protected override async Task OnInitializedAsync() => await LoadTodosAsync();

    private async Task LoadTodosAsync()
    {
        var cts = new CancellationTokenSource();
        var token = cts.Token;
        var previousCts = Interlocked.Exchange(ref _loadCts, cts);
        if (previousCts is not null)
        {
            await previousCts.CancelAsync();
            previousCts.Dispose();
        }

        if (token.IsCancellationRequested)
        {
            return;
        }

        try
        {
            var items = await TodoService.GetTodosAsync(token);
            if (!token.IsCancellationRequested)
            {
                Items = items;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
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
        var trimmed = NewTaskTitle.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            ValidationMessage = "Please enter a task name.";
            return;
        }

        ValidationMessage = null;
        await TodoService.AddTodoAsync(trimmed, GetActiveToken());
        NewTaskTitle = string.Empty;
        IsAdding = false;
        await LoadTodosAsync();
    }

    private async Task ToggleCompleteAsync(Guid id)
    {
        await TodoService.ToggleCompleteAsync(id, GetActiveToken());
        await LoadTodosAsync();
    }

    private async Task ToggleImportantAsync(Guid id)
    {
        await TodoService.ToggleImportantAsync(id, GetActiveToken());
        await LoadTodosAsync();
    }

    private async Task DeleteAsync(Guid id)
    {
        await TodoService.DeleteTodoAsync(id, GetActiveToken());
        await LoadTodosAsync();
    }

    private CancellationToken GetActiveToken() => _loadCts?.Token ?? CancellationToken.None;

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        var cts = Interlocked.Exchange(ref _loadCts, null);
        if (cts is null)
        {
            return;
        }

        cts.Cancel();
        cts.Dispose();
    }
}
