using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Application.Persistence;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

public sealed class CarChartsServiceTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private CarChartsService _charts = null!;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _charts = new CarChartsService(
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

    private async Task<CarCharts> Charts(int carId) =>
        await _charts.GetAsync(carId) ?? throw new InvalidOperationException("Car not found.");

    private Task<int> Cost(int carId, DateOnly date, decimal amount, EntryCategory category = EntryCategory.Other) =>
        _entries.AddAsync(carId, new EntryInput { Date = date, Category = category, Title = "Cost", Amount = amount });

    private Task<int> Fill(int carId, DateOnly date, decimal amount, decimal? quantity) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = date,
            Category = EntryCategory.FuelCharging,
            Title = "Fill",
            Amount = amount,
            Quantity = quantity,
            IsFullTank = true,
        });

    [Fact]
    public async Task Year_disc_sums_the_current_year_per_month_and_marks_the_current_and_highest_month()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2025, 9, 1), 999m);
        await Cost(golf, new DateOnly(2026, 1, 5), 100m);
        await Cost(golf, new DateOnly(2026, 1, 20), 20m);
        await Cost(golf, new DateOnly(2026, 9, 12), 700m);
        await Cost(golf, new DateOnly(2026, 9, 26), 31m);
        await Cost(golf, new DateOnly(2026, 12, 8), 74.21m);

        var disc = (await Charts(golf)).YearDisc.Value!;

        Assert.Equal(2026, disc.Year);
        Assert.Equal(925.21m, disc.Total);
        Assert.Equal([120m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 731m, 0m, 0m, 74.21m], disc.Months);
        Assert.Equal(12, disc.CurrentMonth);
        Assert.Equal(9, disc.HighestMonth);
        Assert.Equal(731m, disc.Max);
    }

    [Fact]
    public async Task Year_disc_of_a_car_without_entries_this_year_shows_the_year_of_its_latest_entry()
    {
        var fiesta = await _cars.CreateAsync(new CarInput { Name = "Fiesta", SaleDate = new DateOnly(2024, 6, 30), SalePrice = 1000m });
        await Cost(fiesta, new DateOnly(2023, 2, 1), 50m);
        await Cost(fiesta, new DateOnly(2024, 3, 1), 80m);

        var disc = (await Charts(fiesta)).YearDisc.Value!;

        Assert.Equal(2024, disc.Year);
        Assert.Equal(80m, disc.Total);
        Assert.Null(disc.CurrentMonth);
        Assert.Equal(3, disc.HighestMonth);
    }

    [Fact]
    public async Task A_car_without_entries_explains_every_chart_instead_of_drawing_it()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });

        var charts = await Charts(golf);

        Assert.Null(charts.YearDisc.Value);
        Assert.False(string.IsNullOrWhiteSpace(charts.YearDisc.Unavailable));
        Assert.Null(charts.RunningCostsByCategory.Value);
        Assert.False(string.IsNullOrWhiteSpace(charts.RunningCostsByCategory.Unavailable));
        Assert.Null(charts.CostPerYear.Value);
        Assert.False(string.IsNullOrWhiteSpace(charts.CostPerYear.Unavailable));
        Assert.Null(charts.FuelPriceTrend.Value);
        Assert.False(string.IsNullOrWhiteSpace(charts.FuelPriceTrend.Unavailable));
    }

    [Fact]
    public async Task Running_costs_by_category_leave_out_the_purchase_and_name_its_amount()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2021, 3, 1), 12900m, EntryCategory.Purchase);
        await Cost(golf, new DateOnly(2025, 1, 1), 400m, EntryCategory.Insurance);
        await Cost(golf, new DateOnly(2026, 1, 1), 450m, EntryCategory.Insurance);
        await Cost(golf, new DateOnly(2026, 3, 1), 900m, EntryCategory.Repair);
        await Cost(golf, new DateOnly(2026, 4, 1), -60m, EntryCategory.Maintenance);
        await Fill(golf, new DateOnly(2026, 5, 1), 70m, 40m);

        var costs = (await Charts(golf)).RunningCostsByCategory.Value!;

        Assert.Equal(12900m, costs.Purchase);
        Assert.Equal(
            [
                new CategoryCost(EntryCategory.Repair, 900m),
                new CategoryCost(EntryCategory.Insurance, 850m),
                new CategoryCost(EntryCategory.FuelCharging, 70m),
                new CategoryCost(EntryCategory.Maintenance, -60m),
            ],
            costs.Categories);
        Assert.Equal(900m, costs.Max);
    }

    [Fact]
    public async Task Running_costs_by_category_need_an_entry_other_than_the_purchase()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2021, 3, 1), 12900m, EntryCategory.Purchase);

        var costs = (await Charts(golf)).RunningCostsByCategory;

        Assert.Null(costs.Value);
        Assert.Contains("purchase", costs.Unavailable, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cost_per_year_covers_every_year_to_today_and_breaks_a_purchase_year_that_would_flatten_the_rest()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2021, 3, 1), 12900m, EntryCategory.Purchase);
        await Cost(golf, new DateOnly(2021, 5, 1), 100m);
        await Cost(golf, new DateOnly(2023, 5, 1), 1500m);
        await Cost(golf, new DateOnly(2025, 5, 1), 3124m);

        var years = (await Charts(golf)).CostPerYear.Value!;

        Assert.Equal(
            [
                new YearCost(2021, 13000m, true),
                new YearCost(2022, 0m, false),
                new YearCost(2023, 1500m, false),
                new YearCost(2024, 0m, false),
                new YearCost(2025, 3124m, false),
                new YearCost(2026, 0m, false),
            ],
            years.Years);
        Assert.Equal(2026, years.CurrentYear);
        Assert.Equal(4000m, years.Scale);
        Assert.Equal([0m, 2000m, 4000m], years.Ticks);
        Assert.True(years.IsBroken(years.Years[0]));
        Assert.False(years.IsBroken(years.Years[4]));
    }

    [Fact]
    public async Task Cost_per_year_keeps_a_purchase_year_whole_when_it_does_not_dwarf_the_others()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Cost(golf, new DateOnly(2025, 3, 1), 3000m, EntryCategory.Purchase);
        await Cost(golf, new DateOnly(2026, 3, 1), 2000m);

        var years = (await Charts(golf)).CostPerYear.Value!;

        Assert.Equal(3000m, years.Scale);
        Assert.Equal([0m, 1000m, 2000m, 3000m], years.Ticks);
        Assert.DoesNotContain(years.Years, years.IsBroken);
    }

    [Fact]
    public async Task Cost_per_year_of_a_sold_car_ends_with_its_sale_year()
    {
        var fiesta = await _cars.CreateAsync(new CarInput { Name = "Fiesta", SaleDate = new DateOnly(2024, 6, 30), SalePrice = 1000m });
        await Cost(fiesta, new DateOnly(2023, 2, 1), 50m);

        var years = (await Charts(fiesta)).CostPerYear.Value!;

        Assert.Equal([2023, 2024], years.Years.Select(y => y.Year));
    }

    [Fact]
    public async Task Fuel_price_trend_has_amount_per_quantity_of_each_fill_oldest_first_on_a_round_axis()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf", FuelType = FuelType.Petrol });
        await Fill(golf, new DateOnly(2026, 3, 1), 73.60m, 40m);
        await Fill(golf, new DateOnly(2024, 1, 10), 64.80m, 40m);
        await Fill(golf, new DateOnly(2025, 6, 1), 70m, null);
        await Fill(golf, new DateOnly(2025, 7, 1), 0m, 0m);
        await Cost(golf, new DateOnly(2025, 8, 1), 500m, EntryCategory.Repair);
        await Fill(golf, new DateOnly(2025, 9, 1), 69.20m, 40m);

        var charts = await Charts(golf);
        var trend = charts.FuelPriceTrend.Value!;

        Assert.Equal(QuantityUnit.Litres, charts.Unit);
        Assert.Equal(
            [
                new FuelPricePoint(new DateOnly(2024, 1, 10), 1.62m),
                new FuelPricePoint(new DateOnly(2025, 9, 1), 1.73m),
                new FuelPricePoint(new DateOnly(2026, 3, 1), 1.84m),
            ],
            trend.Points);
        Assert.Equal(1.6m, trend.Low);
        Assert.Equal(1.9m, trend.High);
        Assert.Equal([1.6m, 1.7m, 1.8m, 1.9m], trend.Ticks);
        Assert.Equal(new DateOnly(2026, 3, 1), trend.Highest.Date);
        Assert.Equal(new DateOnly(2024, 1, 10), trend.Lowest.Date);
    }

    [Fact]
    public async Task Fuel_price_trend_needs_two_fills_with_a_quantity()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf", FuelType = FuelType.Petrol });
        await Fill(golf, new DateOnly(2026, 3, 1), 73.60m, 40m);
        await Fill(golf, new DateOnly(2026, 4, 1), 70m, null);

        var trend = (await Charts(golf)).FuelPriceTrend;

        Assert.Null(trend.Value);
        Assert.Contains("two fills", trend.Unavailable);
    }
}
