using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.UseCases.Tasks;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Tests.TaskManager.Application.UseCases.Tasks;

public sealed class UpdateTaskTests
{
    [Fact]
    public async Task Handle_UpdatesTask_WhenOwnedByUser()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 30, 0, TimeSpan.Zero));
        var userId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        await repo.CreateAsync(
            new TaskItem
            {
                Id = taskId,
                UserId = userId,
                Title = "Old",
                Description = "OldD",
                Status = TaskItemStatus.Todo,
                DueDate = null,
                CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero),
                UpdatedAt = null,
            },
            CancellationToken.None);

        await UpdateTask.Handle(
            new UpdateTask.Request(userId, taskId, "  New  ", "  NewD  ", TaskItemStatus.Done, new DateOnly(2026, 06, 01)),
            repo,
            time,
            CancellationToken.None);

        var updated = await repo.GetByIdAsync(taskId, CancellationToken.None);
        Assert.NotNull(updated);
        Assert.Equal("New", updated!.Title);
        Assert.Equal("NewD", updated.Description);
        Assert.Equal(TaskItemStatus.Done, updated.Status);
        Assert.Equal(new DateOnly(2026, 06, 01), updated.DueDate);
        Assert.Equal(time.Now, updated.UpdatedAt);
    }

    [Fact]
    public async Task Handle_Throws_WhenTaskDoesNotExist()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 30, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            UpdateTask.Handle(
                new UpdateTask.Request(Guid.NewGuid(), Guid.NewGuid(), "New", "", TaskItemStatus.Done, null),
                repo,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenTaskBelongsToAnotherUser()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 30, 0, TimeSpan.Zero));
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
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
                CreatedAt = time.Now,
                UpdatedAt = null,
            },
            CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            UpdateTask.Handle(
                new UpdateTask.Request(otherUserId, taskId, "B", "", TaskItemStatus.Done, null),
                repo,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenTitleIsEmpty()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 30, 0, TimeSpan.Zero));
        var userId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        await repo.CreateAsync(
            new TaskItem
            {
                Id = taskId,
                UserId = userId,
                Title = "Old",
                Description = "",
                Status = TaskItemStatus.Todo,
                DueDate = null,
                CreatedAt = time.Now,
                UpdatedAt = null,
            },
            CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            UpdateTask.Handle(
                new UpdateTask.Request(userId, taskId, "   ", "", TaskItemStatus.Todo, null),
                repo,
                time,
                CancellationToken.None));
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
            _tasks.Add(task.Id, task);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(TaskItem task, CancellationToken cancellationToken)
        {
            _tasks[task.Id] = task;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

