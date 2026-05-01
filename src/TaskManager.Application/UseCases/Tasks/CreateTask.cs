using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.UseCases.Tasks;

public static class CreateTask
{
    public sealed record Request(Guid UserId, string Title, string Description, TaskItemStatus Status, DateOnly? DueDate);

    public sealed record Response(Guid TaskId);

    public static async Task<Response> Handle(
        Request request,
        ITaskRepository tasks,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty) throw new ArgumentException("UserId is required.", nameof(request));

        var title = (request.Title ?? "").Trim();
        if (title.Length == 0) throw new ArgumentException("Title is required.", nameof(request));
        if (title.Length > 200) throw new ArgumentException("Title must be at most 200 characters.", nameof(request));

        var description = (request.Description ?? "").Trim();
        if (description.Length > 2000) throw new ArgumentException("Description must be at most 2000 characters.", nameof(request));

        var entity = new TaskItem
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Title = title,
            Description = description,
            Status = request.Status,
            DueDate = request.DueDate,
            CreatedAt = timeProvider.GetUtcNow(),
            UpdatedAt = null,
        };

        await tasks.CreateAsync(entity, cancellationToken);
        return new Response(entity.Id);
    }
}

