using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Persistence;

namespace Pitlane.Tests.Persistence;

public class MigrationSmokeTests
{
    [Fact]
    public async Task Migrating_an_empty_database_applies_every_migration()
    {
        await using var database = await new SqliteInMemoryDatabase().MigrateAsync();

        await using var scope = database.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PitlaneDbContext>();

        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Migrating_twice_is_harmless()
    {
        await using var database = await new SqliteInMemoryDatabase().MigrateAsync();

        var exception = await Record.ExceptionAsync(() => database.MigrateAsync());

        Assert.Null(exception);
    }

    [Fact]
    public async Task Making_the_title_optional_keeps_existing_entries_links_and_attachments()
    {
        await using var database = new SqliteInMemoryDatabase();
        await using var scope = database.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PitlaneDbContext>();
        var migrator = db.GetService<IMigrator>();
        // The migration just before Ticket21_OptionalEntryTitle, which rebuilds the Entries table.
        await migrator.MigrateAsync("Ticket8_FuelFields");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Cars (Id, Name, FuelType, IsArchived) VALUES (1, 'Golf', 'Petrol', 0);
            INSERT INTO Entries (Id, CarId, Date, Category, Title, Amount) VALUES (1, 1, '2026-09-12', 'Inspection', 'Main inspection', '138.50');
            INSERT INTO Entries (Id, CarId, Date, Category, Title, Amount, FollowsEntryId) VALUES (2, 1, '2026-12-08', 'Repair', 'Repair', '70.00', 1);
            INSERT INTO Attachments (EntryId, OriginalFileName, ContentType, SizeBytes, StoragePath, UploadedAt)
                VALUES (2, 'invoice.pdf', 'application/pdf', 1, 'a/b.pdf', '2026-12-08 10:00:00');
            """);

        await migrator.MigrateAsync();

        var titles = await db.Database.SqlQueryRaw<string>("SELECT Title AS Value FROM Entries ORDER BY Id").ToListAsync();
        Assert.Equal(["Main inspection", "Repair"], titles);
        var links = await db.Database.SqlQueryRaw<int>("SELECT FollowsEntryId AS Value FROM Entries WHERE Id = 2").ToListAsync();
        Assert.Equal([1], links);
        var attachments = await db.Database.SqlQueryRaw<int>("SELECT EntryId AS Value FROM Attachments").ToListAsync();
        Assert.Equal([2], attachments);
    }
}
