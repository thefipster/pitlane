using Microsoft.EntityFrameworkCore;

namespace Pitlane.Application.Persistence;

public class PitlaneDbContext(DbContextOptions<PitlaneDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PitlaneDbContext).Assembly);
    }
}
