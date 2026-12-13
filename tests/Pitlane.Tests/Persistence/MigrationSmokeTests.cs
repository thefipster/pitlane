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

        await database.MigrateAsync();
    }

    [Fact]
    public async Task Making_the_title_optional_keeps_existing_titles()
    {
        await using var database = new SqliteInMemoryDatabase();
        await using var scope = database.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PitlaneDbContext>();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("Ticket8_FuelFields");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Cars (Id, Name, FuelType, IsArchived) VALUES (1, 'Golf', 'Petrol', 0);
            INSERT INTO Entries (CarId, Date, Category, Title, Amount) VALUES (1, '2026-12-08', 'FuelCharging', 'Fuel', '70.00');
            """);

        await migrator.MigrateAsync();

        var titles = await db.Database.SqlQueryRaw<string?>("SELECT Title AS Value FROM Entries").ToListAsync();
        Assert.Equal(["Fuel"], titles);
    }
}
