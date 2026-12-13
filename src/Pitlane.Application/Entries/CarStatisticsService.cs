using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Computes a car's <see cref="CarStatistics"/> from its entries (SPEC §3.4).</summary>
public sealed class CarStatisticsService(IDbContextFactory<PitlaneDbContext> dbFactory, TimeProvider clock)
{
    /// <summary>The car's key figures, or <c>null</c> if the car doesn't exist.</summary>
    public async Task<CarStatistics?> GetAsync(int carId, CancellationToken cancellationToken = default)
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

        var unit = car.FuelType.QuantityUnit();
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var total = entries.Sum(e => e.Amount);
        var net = total - (car.SalePrice ?? 0m);

        return new CarStatistics(
            unit,
            total,
            car.SalePrice,
            net,
            entries.Count == 0 ? null : entries[0].Date,
            RunningCostPerMonth(entries, end: car.SaleDate ?? today),
            CostPerKmOf(entries, net),
            AverageConsumption(entries),
            LastFuelPriceOf(entries, unit));
    }

    /// <summary>
    /// Total without Purchase entries ÷ months owned. Months owned count calendar months from the first
    /// entry's month to the end month (sale date or today), at least one.
    /// </summary>
    private static Statistic<RunningCost> RunningCostPerMonth(IReadOnlyList<Entry> entries, DateOnly end)
    {
        if (entries.Count == 0)
        {
            return Statistic<RunningCost>.Missing("Add the first entry to see the running cost per month.");
        }

        var start = entries[0].Date;
        var months = Math.Max(1, (end.Year - start.Year) * 12 + end.Month - start.Month);
        var running = entries.Where(e => e.Category != EntryCategory.Purchase).Sum(e => e.Amount);
        return Statistic<RunningCost>.Of(new RunningCost(running / months, months));
    }

    /// <summary>Net cost ÷ (max odometer − min odometer); hidden with fewer than two odometer readings.</summary>
    private static Statistic<CostPerKm> CostPerKmOf(IReadOnlyList<Entry> entries, decimal netCost)
    {
        var readings = entries.Where(e => e.Odometer is not null).Select(e => e.Odometer!.Value).ToList();
        if (readings.Count < 2)
        {
            return Statistic<CostPerKm>.Missing("Needs at least two odometer readings to know the distance driven.");
        }

        var distance = readings.Max() - readings.Min();
        if (distance <= 0)
        {
            return Statistic<CostPerKm>.Missing("All odometer readings are the same, so no distance has been driven yet.");
        }

        return Statistic<CostPerKm>.Of(new CostPerKm(netCost / distance, distance));
    }

    /// <summary>
    /// Average consumption between full fills only. For each full fill, the quantities of all fills since the
    /// previous full fill (partials included) are divided by the km since that previous full fill. A stretch is
    /// skipped when either full fill lacks an odometer reading, a fill in it lacks a quantity, or no distance was
    /// driven. The average is weighted by distance: all usable quantities ÷ all usable km.
    /// </summary>
    private static Statistic<Consumption> AverageConsumption(IReadOnlyList<Entry> entries)
    {
        Entry? previousFull = null;
        decimal quantitySince = 0m;
        var stretchComplete = true;
        decimal totalQuantity = 0m;
        var totalDistance = 0;

        foreach (var fill in entries.Where(e => e.Category == EntryCategory.FuelCharging))
        {
            if (fill.Quantity is { } quantity)
            {
                quantitySince += quantity;
            }
            else
            {
                stretchComplete = false;
            }

            if (fill.IsFullTank != true)
            {
                continue;
            }

            if (previousFull?.Odometer is { } from && fill.Odometer is { } to && to > from && stretchComplete)
            {
                totalQuantity += quantitySince;
                totalDistance += to - from;
            }

            previousFull = fill;
            quantitySince = 0m;
            stretchComplete = true;
        }

        if (totalDistance == 0)
        {
            return Statistic<Consumption>.Missing(
                "Needs two full fills with odometer readings; partial fills in between are added to the next full one.");
        }

        return Statistic<Consumption>.Of(new Consumption(totalQuantity / totalDistance * 100m, totalDistance));
    }

    /// <summary>Amount ÷ quantity of the latest fill (by date, then id) that has a quantity above zero.</summary>
    private static Statistic<FuelPrice> LastFuelPriceOf(IReadOnlyList<Entry> entries, QuantityUnit unit)
    {
        var last = entries.LastOrDefault(e => e.Category == EntryCategory.FuelCharging && e.Quantity > 0m);
        return last is null
            ? Statistic<FuelPrice>.Missing($"Log a fill with its quantity in {unit.Symbol()} to see the price per {unit.PerName()}.")
            : Statistic<FuelPrice>.Of(new FuelPrice(last.Amount / last.Quantity!.Value, last.Date));
    }
}