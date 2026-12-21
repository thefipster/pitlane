using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Application.Persistence;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

public sealed class CarStatisticsServiceTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private CarStatisticsService _statistics = null!;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _statistics = new CarStatisticsService(
            _scope.ServiceProvider.GetRequiredService<IDbContextFactory<PitlaneDbContext>>(),
            new FixedClock(Today));
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private sealed class FixedClock(DateOnly today) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private async Task<CarStatistics> Stats(int carId) =>
        await _statistics.GetAsync(carId) ?? throw new InvalidOperationException("Car not found.");

    private Task<int> Cost(int carId, DateOnly date, decimal amount, EntryCategory category = EntryCategory.Other, int? odometer = null) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = date,
            Category = category,
            Title = "Cost",
            Amount = amount,
            Odometer = odometer,
        });

    private Task<int> Fill(int carId, DateOnly date, decimal amount, decimal? quantity, bool full, int? odometer) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = date,
            Category = EntryCategory.FuelCharging,
            Title = full ? "Full tank" : "Partial",
            Amount = amount,
            Quantity = quantity,
            IsFullTank = full,
            Odometer = odometer,
        });

    [Fact]
    public async Task Total_cost_sums_all_entries_including_credits_and_net_cost_subtracts_the_sale_price()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf", SaleDate = new DateOnly(2026, 6, 30), SalePrice = 4000m });
        await Cost(golf, new DateOnly(2024, 1, 10), 9500m, EntryCategory.Purchase);
        await Cost(golf, new DateOnly(2025, 3, 1), 600m, EntryCategory.Insurance);
        await Cost(golf, new DateOnly(2025, 4, 1), -100m, EntryCategory.Insurance);

        var stats = await Stats(golf);

        Assert.Equal(10000m, stats.TotalCost);
        Assert.Equal(4000m, stats.SalePrice);
        Assert.Equal(6000m, stats.NetCost);
        Assert.Equal(new DateOnly(2024, 1, 10), stats.FirstEntryDate);
    }

    [Fact]
    public async Task Net_cost_equals_total_cost_while_the_car_is_not_sold()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2025, 3, 1), 600m);

        var stats = await Stats(golf);

        Assert.Null(stats.SalePrice);
        Assert.Equal(600m, stats.NetCost);
    }

    [Fact]
    public async Task Running_cost_per_month_leaves_out_purchases_and_spreads_over_months_owned_until_today()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2024, 1, 10), 9500m, EntryCategory.Purchase);
        await Cost(golf, new DateOnly(2025, 3, 1), 800m, EntryCategory.Insurance);
        await Cost(golf, new DateOnly(2025, 4, 1), -100m, EntryCategory.Insurance);

        var running = (await Stats(golf)).RunningCostPerMonth.Value!;

        // January 2024 to December 2026 (today) is 35 months; 700 € without the purchase.
        Assert.Equal(35, running.Months);
        Assert.Equal(20m, running.PerMonth);
    }

    [Fact]
    public async Task Running_cost_per_month_ends_at_the_sale_date_of_a_sold_car()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf", SaleDate = new DateOnly(2025, 7, 31), SalePrice = 3000m });
        await Cost(golf, new DateOnly(2024, 1, 10), 9500m, EntryCategory.Purchase);
        await Cost(golf, new DateOnly(2025, 3, 1), 900m, EntryCategory.Insurance);

        var running = (await Stats(golf)).RunningCostPerMonth.Value!;

        Assert.Equal(18, running.Months);
        Assert.Equal(50m, running.PerMonth);
    }

    [Fact]
    public async Task Running_cost_per_month_counts_at_least_one_month()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2026, 12, 1), 9500m, EntryCategory.Purchase);
        await Cost(golf, new DateOnly(2026, 12, 2), 80m);

        var running = (await Stats(golf)).RunningCostPerMonth.Value!;

        Assert.Equal((80m, 1), (running.PerMonth, running.Months));
    }

    [Fact]
    public async Task A_car_without_entries_explains_why_it_has_no_running_cost()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });

        var stats = await Stats(golf);

        Assert.Null(stats.RunningCostPerMonth.Value);
        Assert.False(string.IsNullOrWhiteSpace(stats.RunningCostPerMonth.Unavailable));
        Assert.Null(stats.FirstEntryDate);
        Assert.Equal(0m, stats.TotalCost);
    }

    [Fact]
    public async Task Cost_per_km_divides_net_cost_by_the_distance_between_lowest_and_highest_odometer()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf", SaleDate = new DateOnly(2026, 6, 1), SalePrice = 2000m });
        await Cost(golf, new DateOnly(2024, 1, 10), 9500m, EntryCategory.Purchase, odometer: 40000);
        await Cost(golf, new DateOnly(2025, 1, 10), 500m, odometer: 52000);
        await Cost(golf, new DateOnly(2025, 6, 10), 300m);
        await Cost(golf, new DateOnly(2026, 5, 10), 200m, odometer: 60000);

        var perKm = (await Stats(golf)).CostPerKm.Value!;

        // Net cost 10.500 − 2.000 = 8.500 € over 20.000 km.
        Assert.Equal(20000, perKm.Distance);
        Assert.Equal(0.425m, perKm.PerKm);
    }

    [Fact]
    public async Task Cost_per_km_is_hidden_with_fewer_than_two_odometer_readings()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2024, 1, 10), 9500m, EntryCategory.Purchase, odometer: 40000);
        await Cost(golf, new DateOnly(2025, 1, 10), 500m);

        var perKm = (await Stats(golf)).CostPerKm;

        Assert.Null(perKm.Value);
        Assert.Contains("two odometer readings", perKm.Unavailable);
    }

    [Fact]
    public async Task Cost_per_km_needs_some_distance_driven()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2024, 1, 10), 9500m, odometer: 40000);
        await Cost(golf, new DateOnly(2025, 1, 10), 500m, odometer: 40000);

        var perKm = (await Stats(golf)).CostPerKm;

        Assert.Null(perKm.Value);
        Assert.False(string.IsNullOrWhiteSpace(perKm.Unavailable));
    }

    [Fact]
    public async Task Consumption_sums_partial_fills_into_the_next_full_fill_and_averages_over_all_stretches()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf", FuelType = FuelType.Petrol });
        await Fill(golf, new DateOnly(2026, 1, 5), 50m, 20m, full: false, odometer: 9800);  // before the first full fill: ignored
        await Fill(golf, new DateOnly(2026, 1, 10), 70m, 40m, full: true, odometer: 10000);
        await Fill(golf, new DateOnly(2026, 2, 1), 35m, 20m, full: false, odometer: 10300);
        await Fill(golf, new DateOnly(2026, 2, 20), 28m, 16m, full: true, odometer: 10600);
        await Fill(golf, new DateOnly(2026, 3, 15), 52m, 30m, full: true, odometer: 11000);

        var stats = await Stats(golf);
        var consumption = stats.AverageConsumption.Value!;

        // (20 + 16) L over 600 km and 30 L over 400 km: 66 L over 1.000 km.
        Assert.Equal(QuantityUnit.Litres, stats.Unit);
        Assert.Equal(1000, consumption.Distance);
        Assert.Equal(6.6m, consumption.Per100Km);
    }

    [Fact]
    public async Task Consumption_skips_stretches_whose_full_fills_have_no_odometer()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Fill(golf, new DateOnly(2026, 1, 10), 70m, 40m, full: true, odometer: 10000);
        await Fill(golf, new DateOnly(2026, 2, 1), 50m, 30m, full: true, odometer: null);
        await Fill(golf, new DateOnly(2026, 3, 1), 60m, 35m, full: true, odometer: 11000);
        await Fill(golf, new DateOnly(2026, 3, 20), 20m, 10m, full: false, odometer: null);  // partial without odometer still counts
        await Fill(golf, new DateOnly(2026, 4, 1), 40m, 20m, full: true, odometer: 11500);

        var consumption = (await Stats(golf)).AverageConsumption.Value!;

        // Only 11.000 → 11.500 km is usable: (10 + 20) L over 500 km.
        Assert.Equal(500, consumption.Distance);
        Assert.Equal(6.0m, consumption.Per100Km);
    }

    [Fact]
    public async Task Consumption_needs_two_full_fills_with_odometer()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Fill(golf, new DateOnly(2026, 1, 10), 70m, 40m, full: true, odometer: 10000);
        await Fill(golf, new DateOnly(2026, 2, 1), 35m, 20m, full: false, odometer: 10300);
        await Fill(golf, new DateOnly(2026, 3, 1), 60m, 35m, full: true, odometer: null);

        var consumption = (await Stats(golf)).AverageConsumption;

        Assert.Null(consumption.Value);
        Assert.Contains("full", consumption.Unavailable);
    }

    [Fact]
    public async Task Consumption_of_an_electric_car_is_in_kilowatthours()
    {
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe", FuelType = FuelType.Electric });
        await Fill(zoe, new DateOnly(2026, 1, 10), 20m, 40m, full: true, odometer: 10000);
        await Fill(zoe, new DateOnly(2026, 2, 1), 18m, 36m, full: true, odometer: 10200);

        var stats = await Stats(zoe);

        Assert.Equal(QuantityUnit.Kilowatthours, stats.Unit);
        Assert.Equal(18m, stats.AverageConsumption.Value!.Per100Km);
    }

    [Fact]
    public async Task Last_fuel_price_is_amount_per_quantity_of_the_latest_fill_with_a_quantity()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Fill(golf, new DateOnly(2026, 11, 2), 66.40m, 40m, full: true, odometer: 10000);
        await Fill(golf, new DateOnly(2026, 12, 8), 74.25m, 41.25m, full: false, odometer: null);
        await Fill(golf, new DateOnly(2026, 12, 9), 20m, null, full: false, odometer: null);  // no quantity: no price
        await Fill(golf, new DateOnly(2026, 10, 1), 50m, 25m, full: true, odometer: 9500);

        var price = (await Stats(golf)).LastFuelPrice.Value!;

        Assert.Equal(1.80m, price.PerUnit);
        Assert.Equal(new DateOnly(2026, 12, 8), price.Date);
    }

    [Fact]
    public async Task Last_fuel_price_explains_when_no_fill_has_a_quantity()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2026, 11, 2), 300m);

        var price = (await Stats(golf)).LastFuelPrice;

        Assert.Null(price.Value);
        Assert.False(string.IsNullOrWhiteSpace(price.Unavailable));
    }

    [Fact]
    public async Task A_missing_car_has_no_statistics()
    {
        Assert.Null(await _statistics.GetAsync(999));
    }
}