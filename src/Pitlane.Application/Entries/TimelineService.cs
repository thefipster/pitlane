using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Reads a car's entries as a <see cref="Timeline"/>: reverse-chronological, grouped by year and month, with totals.</summary>
public sealed class TimelineService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    public async Task<Timeline> GetAsync(int carId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entries = await db.Set<Entry>().AsNoTracking()
            .Where(e => e.CarId == carId)
            .ToListAsync(cancellationToken);
        var fuelType = await db.Set<Car>().Where(c => c.Id == carId).Select(c => c.FuelType).FirstOrDefaultAsync(cancellationToken);
        var quantityUnit = fuelType.QuantityUnit();

        // Sorting and summing happen in memory: SQLite stores decimals as text and can't order or sum them.
        var rows = entries
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .Select(e => new TimelineRow(e) { QuantityUnit = quantityUnit })
            .ToList();

        return Build(rows);
    }

    private static Timeline Build(IReadOnlyList<TimelineRow> rows)
    {
        var years = rows
            .GroupBy(r => r.Entry.Date.Year)
            .Select(year =>
            {
                var months = year
                    .GroupBy(r => r.Entry.Date.Month)
                    .Select(month => new TimelineMonth(year.Key, month.Key, month.Sum(r => r.Entry.Amount), month.ToList()))
                    .ToList();
                return new TimelineYear(year.Key, months.Sum(m => m.Total), months);
            })
            .ToList();

        return new Timeline(years);
    }
}
