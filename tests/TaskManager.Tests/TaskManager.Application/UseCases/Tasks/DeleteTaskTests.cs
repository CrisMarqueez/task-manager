using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.UseCases.Tasks;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Tests.TaskManager.Application.UseCases.Tasks;

public sealed class DeleteTaskTests
{
    [Fact]
    public async Task Handle_DeletesTask_WhenOwnedByUser()
    {
        var repo = new FakeTasksRepository();
        var userId = Guid.NewGuid();
        var taskId = Guid.NewGuid();

        await repo.CreateAsync(
            new TaskItem
            {
                Id = taskId,
                UserId = userId,
                Title = "A",
                Description = "",
                Status = TaskItemStatus.Todo,
                DueDate = null,
                CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero),
                UpdatedAt = null,
            },
            CancellationToken.None);

        await DeleteTask.Handle(new DeleteTask.Request(userId, taskId), repo, CancellationToken.None);

        var deleted = await repo.GetByIdAsync(taskId, CancellationToken.None);
        Assert.Null(deleted);
    }

    [Fact]
    public async Task Handle_Noops_WhenTaskDoesNotExist()
    {
        var repo = new FakeTasksRepository();
        await DeleteTask.Handle(new DeleteTask.Request(Guid.NewGuid(), Guid.NewGuid()), repo, CancellationToken.None);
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
            DeleteTask.Handle(new DeleteTask.Request(otherId, taskId), repo, CancellationToken.None));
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

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            _tasks.Remove(id);
            return Task.CompletedTask;
        }
    }
}

