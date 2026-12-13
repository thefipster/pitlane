using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>A car with all its entries, oldest first (by date, then id): the input of the statistics services.</summary>
internal sealed record CarEntries(Car Car, IReadOnlyList<Entry> Entries)
{
    /// <summary>The car and its entries, or <c>null</c> if the car doesn't exist.</summary>
    public static async Task<CarEntries?> LoadAsync(PitlaneDbContext db, int carId, CancellationToken cancellationToken)
    {
        var car = await db.Set<Car>().AsNoTracking().FirstOrDefaultAsync(c => c.Id == carId, cancellationToken);
        return car is null ? null : new CarEntries(car, await EntriesOfAsync(db, carId, cancellationToken));
    }

    /// <summary>
    /// A car's entries, oldest first. Sorted in memory, as all sums over them must be: SQLite stores decimals as text.
    /// </summary>
    public static async Task<IReadOnlyList<Entry>> EntriesOfAsync(PitlaneDbContext db, int carId, CancellationToken cancellationToken) =>
        (await db.Set<Entry>().AsNoTracking()
            .Where(e => e.CarId == carId)
            .ToListAsync(cancellationToken))
        .OrderBy(e => e.Date)
        .ThenBy(e => e.Id)
        .ToList();
}
