using Microsoft.Data.Sqlite;
using TaskManager.Application.Abstractions.Security;
using TaskManager.Domain;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Sqlite;

public sealed class DatabaseInitializer(
    SqliteConnectionFactory connectionFactory,
    IPasswordHasher passwordHasher,
    TimeProvider timeProvider)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await CreateSchemaAsync(connection, cancellationToken);
        await SeedAsync(connection, passwordHasher, timeProvider, cancellationToken);
    }

    private static async Task CreateSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        var sql = """
        PRAGMA foreign_keys = ON;

        CREATE TABLE IF NOT EXISTS users (
            id TEXT NOT NULL PRIMARY KEY,
            email TEXT NOT NULL UNIQUE,
            password_hash TEXT NOT NULL,
            created_at TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS tasks (
            id TEXT NOT NULL PRIMARY KEY,
            user_id TEXT NOT NULL,
            title TEXT NOT NULL,
            description TEXT NOT NULL,
            status INTEGER NOT NULL,
            due_date TEXT NULL,
            created_at TEXT NOT NULL,
            updated_at TEXT NULL,
            FOREIGN KEY(user_id) REFERENCES users(id) ON DELETE CASCADE
        );
        """;

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task SeedAsync(
        SqliteConnection connection,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        // Idempotent seed: only runs if no users exist yet.
        await using var countCmd = connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(1) FROM users;";
        var usersCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync(cancellationToken));
        if (usersCount > 0) return;

        var user = new User
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Email = "demo@demo.com",
            PasswordHash = passwordHasher.Hash("Demo123!"),
            CreatedAt = timeProvider.GetUtcNow(),
        };

        // Insert demo user (generated hash).
        await using (var insertUser = connection.CreateCommand())
        {
            insertUser.CommandText = """
            INSERT INTO users (id, email, password_hash, created_at)
            VALUES ($id, $email, $password_hash, $created_at);
            """;
            insertUser.Parameters.AddWithValue("$id", user.Id.ToString());
            insertUser.Parameters.AddWithValue("$email", user.Email);
            insertUser.Parameters.AddWithValue("$password_hash", user.PasswordHash);
            insertUser.Parameters.AddWithValue("$created_at", user.CreatedAt.ToString("O"));
            await insertUser.ExecuteNonQueryAsync(cancellationToken);
        }

        // Seed tasks associated with the demo user.
        var now = user.CreatedAt;
        var tasks = new[]
        {
            new TaskItem
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                UserId = user.Id,
                Title = "First task",
                Description = "Seeded demo task.",
                Status = TaskItemStatus.Todo,
                DueDate = new DateOnly(2026, 06, 01),
                CreatedAt = now,
                UpdatedAt = null,
            },
            new TaskItem
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                UserId = user.Id,
                Title = "Task in progress",
                Description = "",
                Status = TaskItemStatus.InProgress,
                DueDate = null,
                CreatedAt = now,
                UpdatedAt = null,
            },
        };

        foreach (var task in tasks)
        {
            await using var insertTask = connection.CreateCommand();
            insertTask.CommandText = """
            INSERT INTO tasks (id, user_id, title, description, status, due_date, created_at, updated_at)
            VALUES ($id, $user_id, $title, $description, $status, $due_date, $created_at, $updated_at);
            """;
            insertTask.Parameters.AddWithValue("$id", task.Id.ToString());
            insertTask.Parameters.AddWithValue("$user_id", task.UserId.ToString());
            insertTask.Parameters.AddWithValue("$title", task.Title);
            insertTask.Parameters.AddWithValue("$description", task.Description);
            insertTask.Parameters.AddWithValue("$status", (int)task.Status);
            insertTask.Parameters.AddWithValue("$due_date", task.DueDate is null ? DBNull.Value : task.DueDate.Value.ToString("yyyy-MM-dd"));
            insertTask.Parameters.AddWithValue("$created_at", task.CreatedAt.ToString("O"));
            insertTask.Parameters.AddWithValue("$updated_at", task.UpdatedAt is null ? DBNull.Value : task.UpdatedAt.Value.ToString("O"));
            await insertTask.ExecuteNonQueryAsync(cancellationToken);
        }
    }
}

