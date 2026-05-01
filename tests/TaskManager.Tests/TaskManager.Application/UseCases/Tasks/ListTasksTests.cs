using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.UseCases.Tasks;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Tests.TaskManager.Application.UseCases.Tasks;

public sealed class ListTasksTests
{
    [Fact]
    public async Task Handle_ReturnsOnlyTasksForUser_InCreatedAtOrder()
    {
        var repo = new FakeTasksRepository();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        await repo.CreateAsync(
            new TaskItem
            {
                Id = Guid.NewGuid(),
                UserId = userA,
                Title = "A2",
                Description = "",
                Status = TaskItemStatus.Todo,
                DueDate = null,
                CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 2, 0, TimeSpan.Zero),
                UpdatedAt = null,
            },
            CancellationToken.None);

        await repo.CreateAsync(
            new TaskItem
            {
                Id = Guid.NewGuid(),
                UserId = userA,
                Title = "A1",
                Description = "",
                Status = TaskItemStatus.Todo,
                DueDate = null,
                CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 1, 0, TimeSpan.Zero),
                UpdatedAt = null,
            },
            CancellationToken.None);

        await repo.CreateAsync(
            new TaskItem
            {
                Id = Guid.NewGuid(),
                UserId = userB,
                Title = "B1",
                Description = "",
                Status = TaskItemStatus.Todo,
                DueDate = null,
                CreatedAt = new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero),
                UpdatedAt = null,
            },
            CancellationToken.None);

        var result = await ListTasks.Handle(new ListTasks.Request(userA), repo, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal("A1", result[0].Title);
        Assert.Equal("A2", result[1].Title);
        Assert.All(result, t => Assert.Equal(userA, t.UserId));
    }

    [Fact]
    public async Task Handle_Throws_WhenUserIdIsEmpty()
    {
        var repo = new FakeTasksRepository();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            ListTasks.Handle(new ListTasks.Request(Guid.Empty), repo, CancellationToken.None));
    }

    private sealed class FakeTasksRepository : ITaskRepository
    {
        private readonly Dictionary<Guid, TaskItem> _tasks = new();

        public Task<IReadOnlyList<TaskItem>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken)
        {
            var list = _tasks.Values.Where(t => t.UserId == userId).OrderBy(t => t.CreatedAt).ToList();
            return Task.FromResult<IReadOnlyList<TaskItem>>(list);
        }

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

