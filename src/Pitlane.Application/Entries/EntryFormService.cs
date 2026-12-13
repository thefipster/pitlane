using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Loads the <see cref="EntryFormContext"/> the entry form checks its input against while typing.</summary>
public sealed class EntryFormService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    /// <summary>
    /// The context for adding an entry to a car, or for editing <paramref name="editingEntryId"/>.
    /// Returns <c>null</c> if the car does not exist.
    /// </summary>
    public async Task<EntryFormContext?> GetAsync(int carId, int? editingEntryId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var car = await db.Set<Car>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == carId, cancellationToken);
        if (car is null)
        {
            return null;
        }

        var others = await db.Set<Entry>().AsNoTracking()
            .Where(e => e.CarId == carId && e.Id != editingEntryId)
            .ToListAsync(cancellationToken);

        return new EntryFormContext(car.FuelType.QuantityUnit(), editingEntryId, others);
    }
}
