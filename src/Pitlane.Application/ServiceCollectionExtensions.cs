using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pitlane.Application.Attachments;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Application.Export;
using Pitlane.Application.Formatting;
using Pitlane.Application.Persistence;

namespace Pitlane.Application;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the application services, the SQLite-backed persistence and the attachment file store.</summary>
    /// <param name="attachmentsDirectory">Folder for attachment files (<c>/data/attachments</c> in the container).</param>
    public static IServiceCollection AddPitlaneApplication(this IServiceCollection services, string connectionString, string attachmentsDirectory)
    {
        services.AddDbContextFactory<PitlaneDbContext>(options => options.UseSqlite(connectionString));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(new AttachmentStore(attachmentsDirectory));
        services.AddScoped<AttachmentService>();
        services.AddScoped<CarService>();
        services.AddScoped<EntryService>();
        services.AddScoped<TimelineService>();
        services.AddScoped<EntryThreadService>();
        services.AddScoped<CarTotalsService>();
        services.AddScoped<CarStatisticsService>();
        services.AddScoped<CarChartsService>();
        services.AddScoped<EntryFormService>();
        services.AddScoped<InspectionDueService>();
        services.AddScoped<HomeOverviewService>();
        services.AddScoped<CsvExportService>();
        return services;
    }

    /// <summary>
    /// Registers the shared <see cref="PitlaneFormatter"/> for the configured currency (<c>PITLANE_CURRENCY</c>)
    /// and culture (<c>PITLANE_CULTURE</c>); blank values fall back to EUR and de-DE.
    /// </summary>
    public static IServiceCollection AddPitlaneFormatting(this IServiceCollection services, string? currency, string? culture)
    {
        services.AddSingleton(PitlaneFormatter.Create(currency, culture));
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
