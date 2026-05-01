using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.UseCases.Tasks;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Tests.TaskManager.Application.UseCases.Tasks;

public sealed class CreateTaskTests
{
    [Fact]
    public async Task Handle_CreatesTask_ForUser()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));
        var userId = Guid.NewGuid();

        var result = await CreateTask.Handle(
            new CreateTask.Request(userId, "Title", "Desc", TaskItemStatus.Todo, new DateOnly(2026, 06, 01)),
            repo,
            time,
            CancellationToken.None);

        var task = await repo.GetByIdAsync(result.TaskId, CancellationToken.None);
        Assert.NotNull(task);
        Assert.Equal(userId, task!.UserId);
        Assert.Equal("Title", task.Title);
        Assert.Equal("Desc", task.Description);
        Assert.Equal(TaskItemStatus.Todo, task.Status);
        Assert.Equal(new DateOnly(2026, 06, 01), task.DueDate);
        Assert.Equal(time.Now, task.CreatedAt);
        Assert.Null(task.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_Throws_WhenTitleIsEmpty(string title)
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateTask.Handle(
                new CreateTask.Request(Guid.NewGuid(), title, "Desc", TaskItemStatus.Todo, null),
                repo,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenTitleIsTooLong()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        var title = new string('a', 201);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateTask.Handle(
                new CreateTask.Request(Guid.NewGuid(), title, "Desc", TaskItemStatus.Todo, null),
                repo,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Throws_WhenDescriptionIsTooLong()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));

        var description = new string('a', 2001);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateTask.Handle(
                new CreateTask.Request(Guid.NewGuid(), "Title", description, TaskItemStatus.Todo, null),
                repo,
                time,
                CancellationToken.None));
    }

    [Fact]
    public async Task Handle_Trims_Title_And_Description()
    {
        var repo = new FakeTasksRepository();
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 05, 01, 12, 0, 0, TimeSpan.Zero));
        var userId = Guid.NewGuid();

        var result = await CreateTask.Handle(
            new CreateTask.Request(userId, "  Title  ", "  Desc  ", TaskItemStatus.Todo, null),
            repo,
            time,
            CancellationToken.None);

        var task = await repo.GetByIdAsync(result.TaskId, CancellationToken.None);
        Assert.NotNull(task);
        Assert.Equal("Title", task!.Title);
        Assert.Equal("Desc", task.Description);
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
            _tasks.Add(task.Id, task);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(TaskItem task, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

