using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.UseCases.Tasks;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Tests.TaskManager.Application.UseCases.Tasks;

public sealed class GetTaskTests
{
    [Fact]
    public async Task Handle_ReturnsNull_WhenTaskDoesNotExist()
    {
        var repo = new FakeTasksRepository();
        var result = await GetTask.Handle(new GetTask.Request(Guid.NewGuid(), Guid.NewGuid()), repo, CancellationToken.None);
        Assert.Null(result);
    }

    [Fact]
    public async Task Handle_Throws_WhenTaskBelongsToAnotherUser()
    {
        var repo = new FakeTasksRepository();
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        await repo.CreateAsync(
            new TaskItem
            {
                Id = taskId,
                UserId = ownerId,
                Title = "A",
                Description = "",
                Status = TaskItemStatus.Todo,
                DueDate = null,
                CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero),
                UpdatedAt = null,
            },
            CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            GetTask.Handle(new GetTask.Request(otherId, taskId), repo, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_ReturnsTask_WhenOwnedByUser()
    {
        var repo = new FakeTasksRepository();
        var ownerId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        var seeded = new TaskItem
        {
            Id = taskId,
            UserId = ownerId,
            Title = "A",
            Description = "D",
            Status = TaskItemStatus.InProgress,
            DueDate = new DateOnly(2026, 06, 01),
            CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero),
            UpdatedAt = null,
        };
        await repo.CreateAsync(seeded, CancellationToken.None);

        var result = await GetTask.Handle(new GetTask.Request(ownerId, taskId), repo, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(taskId, result!.Id);
        Assert.Equal(ownerId, result.UserId);
        Assert.Equal("A", result.Title);
        Assert.Equal("D", result.Description);
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
        Assert.Equal(new DateOnly(2026, 06, 01), result.DueDate);
    }

    [Fact]
    public async Task Handle_Throws_WhenUserIdIsEmpty()
    {
        var repo = new FakeTasksRepository();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            GetTask.Handle(new GetTask.Request(Guid.Empty, Guid.NewGuid()), repo, CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenTaskIdIsEmpty()
    {
        var repo = new FakeTasksRepository();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            GetTask.Handle(new GetTask.Request(Guid.NewGuid(), Guid.Empty), repo, CancellationToken.None));
    }

    private sealed class FakeTasksRepository : ITaskRepository
    {
        private readonly Dictionary<Guid, TaskItem> _tasks = new();

        public Task<IReadOnlyList<TaskItem>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<TaskItem>>([]);

        public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            _tasks.TryGetValue(id, out var task);
            return Task.FromResult(task);
        }

        public Task CreateAsync(TaskItem task, CancellationToken cancellationToken)
        {
            _tasks[task.Id] = task;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(TaskItem task, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

