using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Application.Abstractions.Repositories;
using TaskManager.Application.Abstractions.Security;
using TaskManager.Infrastructure.Security;
using TaskManager.Infrastructure.Sqlite;
using TaskManager.Infrastructure.Sqlite.Repositories;

namespace TaskManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString =
            configuration["Sqlite:ConnectionString"]
            ?? throw new InvalidOperationException("Sqlite:ConnectionString missing");

        var options = new SqliteOptions { ConnectionString = connectionString };
        var jwtOptions = new JwtOptions
        {
            Issuer = configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer missing"),
            Audience = configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience missing"),
            SigningKey = configuration["Jwt:SigningKey"] ?? throw new InvalidOperationException("Jwt:SigningKey missing"),
        };

        services.AddSingleton(options);
        services.AddSingleton(jwtOptions);
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddSingleton<DatabaseInitializer>();

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddScoped<IUserRepository, SqliteUserRepository>();
        services.AddScoped<ITaskRepository, SqliteTaskRepository>();

        return services;
    }
}

