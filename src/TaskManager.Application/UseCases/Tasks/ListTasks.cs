using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.UseCases.Tasks;

public static class ListTasks
{
    public sealed record Request(Guid UserId);

    public static async Task<IReadOnlyList<TaskItem>> Handle(
        Request request,
        ITaskRepository tasks,
        CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty) throw new ArgumentException("UserId is required.", nameof(request));
        return await tasks.ListByUserIdAsync(request.UserId, cancellationToken);
    }
}

