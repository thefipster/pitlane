using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pitlane.Application.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> create the context without a startup project:
/// <c>dotnet ef migrations add &lt;Name&gt; --project src/Pitlane.Application</c>.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PitlaneDbContext>
{
    public PitlaneDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PitlaneDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options);
}
