using TaskManager.Application.Abstractions.Repositories;

namespace TaskManager.Application.UseCases.Tasks;

public static class DeleteTask
{
    public sealed record Request(Guid UserId, Guid TaskId);

    public static async Task Handle(
        Request request,
        ITaskRepository tasks,
        CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty) throw new ArgumentException("UserId is required.", nameof(request));
        if (request.TaskId == Guid.Empty) throw new ArgumentException("TaskId is required.", nameof(request));

        var existing = await tasks.GetByIdAsync(request.TaskId, cancellationToken);
        if (existing is null) return;
        if (existing.UserId != request.UserId) throw new UnauthorizedAccessException("Task does not belong to the user.");

        await tasks.DeleteAsync(request.TaskId, cancellationToken);
    }
}

