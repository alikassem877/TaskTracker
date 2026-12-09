
using TaskTracker.Models;
using TaskTracker.Repositories;

namespace TaskTracker.Services;

public class TaskService(ITaskRepository taskRepository)
{
    public async Task<TaskItem> AddTaskAsync(
        string title,
        Priority priority,
        int userId,
        int? projectId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var task = new TaskItem(
            Id: 0,
            Title: title,
            Priority: priority,
            IsDone: false,
            ProjectId: projectId,
            UserId: userId
        );

        await taskRepository.AddAsync(task, cancellationToken);

        return task;
    }

    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetAllTasksAsync(
    int userId,
    int page,
    int pageSize,
    bool? isDone,
    Priority? priority,
    string? search,
    int? projectId,
    CancellationToken cancellationToken = default)
    {
        return await taskRepository.GetAllAsync(
            userId,
            page,
            pageSize,
            isDone,
            priority,
            search,
            projectId,
            cancellationToken);
    }

    public async Task<TaskItem> GetTaskByIdAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.GetByIdAsync(
            id, userId, cancellationToken);

        return task ?? throw new TaskNotFoundException(
            $"Task with ID {id} was not found.");
    }

    public async Task CompleteAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var completed = await taskRepository.CompleteAsync(
            id, userId, cancellationToken);

        if (!completed)
            throw new TaskNotFoundException(
                $"Task with ID {id} was not found.");
    }

    public async Task ReopenAsync(
    int id,
    int userId,
    CancellationToken cancellationToken = default)
    {
        var task = await GetTaskByIdAsync(id, userId, cancellationToken);

        await UpdateTaskAsync(
            task with { IsDone = false },
            userId,
            cancellationToken);
    }

    public async Task DeleteTaskAsync(
        int id,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var deleted = await taskRepository.DeleteAsync(
            id, userId, cancellationToken);

        if (!deleted)
            throw new TaskNotFoundException(
                $"Task with ID {id} was not found.");
    }

    public async Task UpdateTaskAsync(
    TaskItem task,
    int userId,
    CancellationToken cancellationToken = default)
    {
        var updated = await taskRepository.UpdateAsync(
            task, userId, cancellationToken);

        if (!updated)
            throw new TaskNotFoundException(
                $"Task with ID {task.Id} was not found.");
    }
}
