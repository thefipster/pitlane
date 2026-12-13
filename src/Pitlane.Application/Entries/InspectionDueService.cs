using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Finds when a car's next inspection is due, for the "Inspection due" badge.</summary>
public sealed class InspectionDueService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    /// <summary>
    /// The next-due date of the car's latest inspection (by date, then by id), or <c>null</c> if the car has
    /// no inspection or its latest inspection has no next-due date.
    /// </summary>
    public async Task<DateOnly?> GetAsync(int carId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Set<Entry>().AsNoTracking()
            .Where(e => e.CarId == carId && e.Category == EntryCategory.Inspection)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .Select(e => e.NextDueDate)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
