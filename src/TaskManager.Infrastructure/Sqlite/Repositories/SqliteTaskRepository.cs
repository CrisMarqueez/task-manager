using Microsoft.Data.Sqlite;
using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Sqlite.Repositories;

internal sealed class SqliteTaskRepository(SqliteConnectionFactory connectionFactory) : ITaskRepository
{
    public async Task<IReadOnlyList<TaskItem>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
        SELECT id, user_id, title, description, status, due_date, created_at, updated_at
        FROM tasks
        WHERE user_id = $user_id
        ORDER BY created_at ASC;
        """;
        cmd.Parameters.AddWithValue("$user_id", userId.ToString());

        var list = new List<TaskItem>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            list.Add(ReadTask(reader));
        }
        return list;
    }

    public async Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
        SELECT id, user_id, title, description, status, due_date, created_at, updated_at
        FROM tasks
        WHERE id = $id
        LIMIT 1;
        """;
        cmd.Parameters.AddWithValue("$id", id.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return ReadTask(reader);
    }

    public async Task CreateAsync(TaskItem task, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
        INSERT INTO tasks (id, user_id, title, description, status, due_date, created_at, updated_at)
        VALUES ($id, $user_id, $title, $description, $status, $due_date, $created_at, $updated_at);
        """;
        AddTaskParameters(cmd, task);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(TaskItem task, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
        UPDATE tasks
        SET title = $title,
            description = $description,
            status = $status,
            due_date = $due_date,
            updated_at = $updated_at
        WHERE id = $id;
        """;

        cmd.Parameters.AddWithValue("$id", task.Id.ToString());
        cmd.Parameters.AddWithValue("$title", task.Title);
        cmd.Parameters.AddWithValue("$description", task.Description);
        cmd.Parameters.AddWithValue("$status", (int)task.Status);
        cmd.Parameters.AddWithValue("$due_date", task.DueDate is null ? DBNull.Value : task.DueDate.Value.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$updated_at", task.UpdatedAt is null ? DBNull.Value : task.UpdatedAt.Value.ToString("O"));

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM tasks WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id.ToString());
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddTaskParameters(SqliteCommand cmd, TaskItem task)
    {
        cmd.Parameters.AddWithValue("$id", task.Id.ToString());
        cmd.Parameters.AddWithValue("$user_id", task.UserId.ToString());
        cmd.Parameters.AddWithValue("$title", task.Title);
        cmd.Parameters.AddWithValue("$description", task.Description);
        cmd.Parameters.AddWithValue("$status", (int)task.Status);
        cmd.Parameters.AddWithValue("$due_date", task.DueDate is null ? DBNull.Value : task.DueDate.Value.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$created_at", task.CreatedAt.ToString("O"));
        cmd.Parameters.AddWithValue("$updated_at", task.UpdatedAt is null ? DBNull.Value : task.UpdatedAt.Value.ToString("O"));
    }

    private static TaskItem ReadTask(SqliteDataReader reader)
    {
        var dueDate = reader.IsDBNull(5) ? (DateOnly?)null : DateOnly.Parse(reader.GetString(5));
        var updatedAt = reader.IsDBNull(7) ? (DateTimeOffset?)null : DateTimeOffset.Parse(reader.GetString(7));

        return new TaskItem
        {
            Id = Guid.Parse(reader.GetString(0)),
            UserId = Guid.Parse(reader.GetString(1)),
            Title = reader.GetString(2),
            Description = reader.GetString(3),
            Status = (TaskItemStatus)reader.GetInt32(4),
            DueDate = dueDate,
            CreatedAt = DateTimeOffset.Parse(reader.GetString(6)),
            UpdatedAt = updatedAt,
        };
    }
}

