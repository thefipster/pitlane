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

    /// <summary>
    /// The entries <paramref name="entryId"/> may follow up on, newest first: all entries of the car except the
    /// entry itself and its (transitive) follow-ups, which would make a cycle. Pass <c>null</c> for a new entry.
    /// </summary>
    public async Task<IReadOnlyList<Entry>> GetFollowUpCandidatesAsync(int carId, int? entryId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entries = await db.Set<Entry>().AsNoTracking().Where(e => e.CarId == carId).ToListAsync(cancellationToken);

        var excluded = entryId is { } id ? EntryThreads.SelfAndFollowUps(id, entries) : [];
        return entries
            .Where(e => !excluded.Contains(e.Id))
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.Id)
            .ToList();
    }
}
