using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Persistence;

namespace Pitlane.Application;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the application services and the SQLite-backed persistence.</summary>
    public static IServiceCollection AddPitlaneApplication(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PitlaneDbContext>(options => options.UseSqlite(connectionString));
        return services;
    }

    /// <summary>
    /// Builds a SQLite connection string for a database file, creating its directory if needed.
    /// </summary>
    public static string SqliteConnectionStringForFile(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        return new SqliteConnectionStringBuilder { DataSource = fullPath }.ToString();
    }

    /// <summary>Creates the database if it does not exist and applies all pending migrations.</summary>
    public static async Task MigratePitlaneDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PitlaneDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
