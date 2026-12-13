using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Builds the <see cref="HomeOverview"/>: this year's spend per car and month, and across active cars.</summary>
public sealed class HomeOverviewService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    /// <summary>The overview for the calendar year of <paramref name="today"/>. Every car, archived ones included, gets a strip.</summary>
    public async Task<HomeOverview> GetAsync(DateOnly today, CancellationToken cancellationToken = default)
    {
        var year = today.Year;
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var cars = await db.Set<Car>().AsNoTracking()
            .Select(c => new { c.Id, c.IsArchived })
            .ToListAsync(cancellationToken);
        var from = new DateOnly(year, 1, 1);
        var to = new DateOnly(year, 12, 31);

        // Summing happens in memory: SQLite stores decimals as text and can't sum them.
        var entriesByCar = (await db.Set<Entry>().AsNoTracking()
                .Where(e => e.Date >= from && e.Date <= to)
                .Select(e => new { e.CarId, e.Date, e.Amount })
                .ToListAsync(cancellationToken))
            .ToLookup(e => e.CarId);

        var monthly = cars.ToDictionary(
            c => c.Id,
            c =>
            {
                var months = new decimal[12];
                foreach (var entry in entriesByCar[c.Id])
                {
                    months[entry.Date.Month - 1] += entry.Amount;
                }

                return (IReadOnlyList<decimal>)months;
            });

        var active = cars.Where(c => !c.IsArchived).Select(c => monthly[c.Id]).ToList();
        return new HomeOverview(
            year,
            today.Month,
            SpentThisYear: active.Sum(m => m.Sum()),
            ActiveCarCount: active.Count,
            LargestMonth: active.SelectMany(m => m).DefaultIfEmpty(0).Max(),
            MonthlySpend: monthly);
    }
}
