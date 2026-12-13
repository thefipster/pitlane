using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application;

namespace Pitlane.Tests.Persistence;

/// <summary>
/// Test harness for persistence tests: an isolated SQLite in-memory database wired up
/// through the same <see cref="ServiceCollectionExtensions.AddPitlaneApplication"/> registration
/// the web app uses. The database lives as long as this object (an anchor connection keeps it open).
/// </summary>
public sealed class SqliteInMemoryDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _anchor;

    public SqliteInMemoryDatabase()
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = $"pitlane-test-{Guid.NewGuid():N}",
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
        }.ToString();

        _anchor = new SqliteConnection(connectionString);
        _anchor.Open();

        Services = new ServiceCollection()
            .AddPitlaneApplication(connectionString)
            .BuildServiceProvider(validateScopes: true);
    }

    public ServiceProvider Services { get; }

    /// <summary>Creates the schema by applying all migrations, as the app does on startup.</summary>
    public async Task<SqliteInMemoryDatabase> MigrateAsync()
    {
        await Services.MigratePitlaneDatabaseAsync();
        return this;
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _anchor.DisposeAsync();
    }
}
