using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Computes the <see cref="CarCharts"/> of a car from its entries (SPEC §3.4, DESIGN.md "Statistics").</summary>
public sealed class CarChartsService(IDbContextFactory<PitlaneDbContext> dbFactory, TimeProvider clock)
{
    /// <summary>The car's chart data, or <c>null</c> if the car doesn't exist.</summary>
    public async Task<CarCharts?> GetAsync(int carId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var car = await db.Set<Car>().AsNoTracking().FirstOrDefaultAsync(c => c.Id == carId, cancellationToken);
        if (car is null)
        {
            return null;
        }

        // Loaded and summed in memory: SQLite stores decimals as text.
        var entries = (await db.Set<Entry>().AsNoTracking()
                .Where(e => e.CarId == carId)
                .ToListAsync(cancellationToken))
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Id)
            .ToList();

        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var unit = car.FuelType.QuantityUnit();
        return new CarCharts(
            unit,
            YearDiscOf(entries, today),
            RunningCostsByCategory(entries),
            CostPerYear(entries, endYear: car.SaleDate?.Year ?? today.Year, today),
            FuelPriceTrendOf(entries, unit));
    }

    /// <summary>
    /// Spend per month of the current year; when the current year has no entries (e.g. a car sold earlier),
    /// of the year of the latest entry instead.
    /// </summary>
    private static Statistic<YearDisc> YearDiscOf(IReadOnlyList<Entry> entries, DateOnly today)
    {
        if (entries.Count == 0)
        {
            return Statistic<YearDisc>.Missing("Add the first entry to see the spend per month.");
        }

        var year = entries.Any(e => e.Date.Year == today.Year) ? today.Year : entries[^1].Date.Year;
        var months = new decimal[12];
        foreach (var entry in entries.Where(e => e.Date.Year == year))
        {
            months[entry.Date.Month - 1] += entry.Amount;
        }

        var highest = months.Max() > 0m ? Array.IndexOf(months, months.Max()) + 1 : (int?)null;
        return Statistic<YearDisc>.Of(new YearDisc(
            year,
            months.Sum(),
            months,
            year == today.Year ? today.Month : null,
            highest));
    }

    /// <summary>Sum per category without Purchase (it would dwarf the rest), highest first; empty categories left out.</summary>
    private static Statistic<CategoryCosts> RunningCostsByCategory(IReadOnlyList<Entry> entries)
    {
        var running = entries
            .Where(e => e.Category != EntryCategory.Purchase)
            .GroupBy(e => e.Category)
            .Select(g => new CategoryCost(g.Key, g.Sum(e => e.Amount)))
            .Where(c => c.Amount != 0m)
            .OrderByDescending(c => c.Amount)
            .ToList();

        if (running.Count == 0)
        {
            return Statistic<CategoryCosts>.Missing(entries.Count == 0
                ? "Add entries to see where the money goes."
                : "Only the purchase is logged so far; running costs show up here once other entries are added.");
        }

        var purchases = entries.Where(e => e.Category == EntryCategory.Purchase).ToList();
        return Statistic<CategoryCosts>.Of(new CategoryCosts(running, purchases.Count == 0 ? null : purchases.Sum(e => e.Amount)));
    }

    /// <summary>
    /// Sum per calendar year from the first entry's year to the end year (sale year or today's year), gaps as zero.
    /// A purchase year more than twice the highest other year would flatten the rest, so the axis is scaled to the
    /// other years and that bar is drawn broken.
    /// </summary>
    private static Statistic<YearCosts> CostPerYear(IReadOnlyList<Entry> entries, int endYear, DateOnly today)
    {
        if (entries.Count == 0)
        {
            return Statistic<YearCosts>.Missing("Add entries to see the cost per year.");
        }

        var first = entries[0].Date.Year;
        var last = Math.Max(endYear, entries[^1].Date.Year);
        var years = Enumerable.Range(first, last - first + 1)
            .Select(year =>
            {
                var inYear = entries.Where(e => e.Date.Year == year).ToList();
                return new YearCost(year, inYear.Sum(e => e.Amount), inYear.Any(e => e.Category == EntryCategory.Purchase));
            })
            .ToList();

        var highest = years.Max(y => y.Amount);
        if (highest <= 0m)
        {
            return Statistic<YearCosts>.Missing("There are no costs above zero yet to compare years.");
        }

        var others = years.Where(y => !y.IncludesPurchase).Select(y => y.Amount).DefaultIfEmpty(0m).Max();
        var top = others > 0m && years.Any(y => y.IncludesPurchase && y.Amount > 2m * others) ? others : highest;
        var (_, scale, ticks) = NiceAxis.For(0m, top);
        return Statistic<YearCosts>.Of(new YearCosts(years, today.Year, scale, ticks));
    }

    /// <summary>Amount ÷ quantity of every Fuel / Charging entry with a quantity above zero, oldest first.</summary>
    private static Statistic<FuelPriceTrend> FuelPriceTrendOf(IReadOnlyList<Entry> entries, QuantityUnit unit)
    {
        var points = entries
            .Where(e => e.Category == EntryCategory.FuelCharging && e.Quantity > 0m)
            .Select(e => new FuelPricePoint(e.Date, e.Amount / e.Quantity!.Value))
            .ToList();

        if (points.Count < 2)
        {
            return Statistic<FuelPriceTrend>.Missing(
                $"Needs at least two fills with their quantity in {unit.Symbol()} to draw a trend.");
        }

        var (low, high, ticks) = NiceAxis.For(points.Min(p => p.PerUnit), points.Max(p => p.PerUnit));
        return Statistic<FuelPriceTrend>.Of(new FuelPriceTrend(points, low, high, ticks));
    }
}
