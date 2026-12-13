using Microsoft.EntityFrameworkCore;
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
}
