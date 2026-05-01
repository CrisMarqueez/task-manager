using Microsoft.Data.Sqlite;
using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Domain.Entities;

namespace TaskManager.Infrastructure.Sqlite.Repositories;

internal sealed class SqliteUserRepository(SqliteConnectionFactory connectionFactory) : IUserRepository
{
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
        SELECT id, email, password_hash, created_at
        FROM users
        WHERE lower(email) = lower($email)
        LIMIT 1;
        """;
        cmd.Parameters.AddWithValue("$email", email);

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;

        return new User
        {
            Id = Guid.Parse(reader.GetString(0)),
            Email = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            CreatedAt = DateTimeOffset.Parse(reader.GetString(3)),
        };
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
        SELECT id, email, password_hash, created_at
        FROM users
        WHERE id = $id
        LIMIT 1;
        """;
        cmd.Parameters.AddWithValue("$id", id.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;

        return new User
        {
            Id = Guid.Parse(reader.GetString(0)),
            Email = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            CreatedAt = DateTimeOffset.Parse(reader.GetString(3)),
        };
    }

    public async Task CreateAsync(User user, CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateAndOpen();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
        INSERT INTO users (id, email, password_hash, created_at)
        VALUES ($id, $email, $password_hash, $created_at);
        """;
        cmd.Parameters.AddWithValue("$id", user.Id.ToString());
        cmd.Parameters.AddWithValue("$email", user.Email);
        cmd.Parameters.AddWithValue("$password_hash", user.PasswordHash);
        cmd.Parameters.AddWithValue("$created_at", user.CreatedAt.ToString("O"));

        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}

