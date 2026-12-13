using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Reads the follow-up thread an entry belongs to (SPEC §2.3 "Thread view").</summary>
public sealed class EntryThreadService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    /// <summary>Returns the whole thread (root and all descendants) of any member, or <c>null</c> if the entry doesn't exist.</summary>
    public async Task<EntryThread?> GetAsync(int entryId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var carId = await db.Set<Entry>().Where(e => e.Id == entryId).Select(e => (int?)e.CarId).SingleOrDefaultAsync(cancellationToken);
        if (carId is null)
        {
            return null;
        }

        var entries = await db.Set<Entry>().AsNoTracking().Where(e => e.CarId == carId).ToListAsync(cancellationToken);
        return EntryThreads.Of(entryId, entries);
    }
}
