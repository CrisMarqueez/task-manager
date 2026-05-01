using Microsoft.Data.Sqlite;

namespace TaskManager.Infrastructure.Sqlite;

public sealed class SqliteConnectionFactory(SqliteOptions options)
{
    public SqliteConnection CreateAndOpen()
    {
        var connection = new SqliteConnection(options.ConnectionString);
        connection.Open();
        return connection;
    }
}

