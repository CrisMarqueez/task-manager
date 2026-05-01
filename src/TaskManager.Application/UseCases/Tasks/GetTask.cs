using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.UseCases.Tasks;

public static class GetTask
{
    public sealed record Request(Guid UserId, Guid TaskId);

    public static async Task<TaskItem?> Handle(
        Request request,
        ITaskRepository tasks,
        CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty) throw new ArgumentException("UserId is required.", nameof(request));
        if (request.TaskId == Guid.Empty) throw new ArgumentException("TaskId is required.", nameof(request));

        var task = await tasks.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null) return null;
        if (task.UserId != request.UserId) throw new UnauthorizedAccessException("Task does not belong to the user.");
        return task;
    }
}

