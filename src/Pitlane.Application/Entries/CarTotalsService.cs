using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Sums a car's entries into <see cref="CarTotals"/>: cost in a year, total cost and latest odometer.</summary>
public sealed class CarTotalsService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    /// <summary>Totals for one car. A car without entries (or a missing car) gets zero totals.</summary>
    public async Task<CarTotals> GetAsync(int carId, int year, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entries = await db.Set<Entry>().AsNoTracking()
            .Where(e => e.CarId == carId)
            .ToListAsync(cancellationToken);
        return Compute(carId, year, entries);
    }

    /// <summary>Totals for every car, archived ones included, keyed by car id.</summary>
    public async Task<IReadOnlyDictionary<int, CarTotals>> GetAllAsync(int year, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var carIds = await db.Set<Car>().Select(c => c.Id).ToListAsync(cancellationToken);
        var entriesByCar = (await db.Set<Entry>().AsNoTracking().ToListAsync(cancellationToken))
            .ToLookup(e => e.CarId);
        return carIds.ToDictionary(id => id, id => Compute(id, year, entriesByCar[id]));
    }

    // Summing happens in memory: SQLite stores decimals as text and can't sum them.
    private static CarTotals Compute(int carId, int year, IEnumerable<Entry> entries)
    {
        var list = entries as IReadOnlyCollection<Entry> ?? entries.ToList();
        var latestOdometer = list
            .Where(e => e.Odometer is not null)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .Select(e => e.Odometer)
            .FirstOrDefault();

        return new CarTotals(
            carId,
            year,
            CostInYear: list.Where(e => e.Date.Year == year).Sum(e => e.Amount),
            TotalCost: list.Sum(e => e.Amount),
            LatestOdometer: latestOdometer);
    }
}
