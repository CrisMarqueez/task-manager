namespace TaskManager.Domain.Entities;

public sealed class TaskItem
{
    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required string Title { get; init; }
    public string Description { get; init; } = "";
    public required TaskItemStatus Status { get; init; }
    public DateOnly? DueDate { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
}

