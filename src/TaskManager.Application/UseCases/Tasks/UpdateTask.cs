using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.UseCases.Tasks;

public static class UpdateTask
{
    public sealed record Request(
        Guid UserId,
        Guid TaskId,
        string Title,
        string Description,
        TaskItemStatus Status,
        DateOnly? DueDate);

    public static async Task Handle(
        Request request,
        ITaskRepository tasks,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty) throw new ArgumentException("UserId is required.", nameof(request));
        if (request.TaskId == Guid.Empty) throw new ArgumentException("TaskId is required.", nameof(request));

        var existing = await tasks.GetByIdAsync(request.TaskId, cancellationToken);
        if (existing is null) throw new InvalidOperationException("Task was not found.");
        if (existing.UserId != request.UserId) throw new UnauthorizedAccessException("Task does not belong to the user.");

        var title = (request.Title ?? "").Trim();
        if (title.Length == 0) throw new ArgumentException("Title is required.", nameof(request));
        if (title.Length > 200) throw new ArgumentException("Title must be at most 200 characters.", nameof(request));

        var description = (request.Description ?? "").Trim();
        if (description.Length > 2000) throw new ArgumentException("Description must be at most 2000 characters.", nameof(request));

        var updated = new TaskItem
        {
            Id = existing.Id,
            UserId = existing.UserId,
            Title = title,
            Description = description,
            Status = request.Status,
            DueDate = request.DueDate,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = timeProvider.GetUtcNow(),
        };

        await tasks.UpdateAsync(updated, cancellationToken);
    }
}

