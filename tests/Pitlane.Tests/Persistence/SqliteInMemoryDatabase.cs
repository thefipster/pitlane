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

    /// <param name="clock">The app clock to use instead of the system clock, for tests that depend on "today".</param>
    public SqliteInMemoryDatabase(TimeProvider? clock = null)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = $"pitlane-test-{Guid.NewGuid():N}",
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
        }.ToString();

        _anchor = new SqliteConnection(connectionString);
        _anchor.Open();

        AttachmentsDirectory = Path.Combine(Path.GetTempPath(), "pitlane-tests", Guid.NewGuid().ToString("N"), "attachments");

        var services = new ServiceCollection();
        if (clock is not null)
        {
            services.AddSingleton(clock);
        }

        Services = services
            .AddPitlaneApplication(connectionString, AttachmentsDirectory)
            .BuildServiceProvider(validateScopes: true);
    }

    public ServiceProvider Services { get; }

    /// <summary>A throwaway folder for attachment files, removed on dispose.</summary>
    public string AttachmentsDirectory { get; }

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
        if (Directory.Exists(AttachmentsDirectory))
        {
            Directory.Delete(Path.GetDirectoryName(AttachmentsDirectory)!, recursive: true);
        }
    }
}
