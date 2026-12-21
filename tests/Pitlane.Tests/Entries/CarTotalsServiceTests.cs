using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

public sealed class CarTotalsServiceTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private CarTotalsService _totals = null!;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _totals = _scope.ServiceProvider.GetRequiredService<CarTotalsService>();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private Task<int> Add(int carId, DateOnly date, decimal amount, int? odometer = null) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = date,
            Category = EntryCategory.Other,
            Title = "Cost",
            Amount = amount,
            Odometer = odometer,
        });

    [Fact]
    public async Task Totals_cover_the_given_year_and_all_time_with_credits_reducing_them()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Add(golf, new DateOnly(2024, 5, 1), 9500.00m);
        await Add(golf, new DateOnly(2026, 1, 15), 420.00m);
        await Add(golf, new DateOnly(2026, 2, 1), -120.00m);
        await Add(golf, new DateOnly(2026, 12, 31), 0m);

        var totals = await _totals.GetAsync(golf, year: 2026);

        Assert.Equal(300.00m, totals.CostInYear);
        Assert.Equal(9800.00m, totals.TotalCost);
    }

    [Fact]
    public async Task A_car_without_entries_has_zero_totals_and_no_odometer()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });

        var totals = await _totals.GetAsync(golf, year: 2026);

        Assert.Equal(0m, totals.CostInYear);
        Assert.Equal(0m, totals.TotalCost);
        Assert.Null(totals.LatestOdometer);
    }

    [Fact]
    public async Task The_latest_odometer_comes_from_the_newest_entry_that_logged_one()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Add(golf, new DateOnly(2026, 9, 12), 138.50m, odometer: 86120);
        await Add(golf, new DateOnly(2026, 12, 8), 74.21m, odometer: 87412);
        await Add(golf, new DateOnly(2026, 12, 10), 12.00m);
        await Add(golf, new DateOnly(2026, 10, 1), 70.00m, odometer: 86900);

        var totals = await _totals.GetAsync(golf, year: 2026);

        Assert.Equal(87412, totals.LatestOdometer);
    }

    [Fact]
    public async Task Totals_for_all_cars_are_per_car_and_include_cars_without_entries()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });
        var fiesta = await _cars.CreateAsync(new CarInput { Name = "Fiesta" });
        await _cars.ArchiveAsync(fiesta);
        await Add(golf, new DateOnly(2026, 3, 1), 100.00m, odometer: 1000);
        await Add(golf, new DateOnly(2025, 3, 1), 50.00m);
        await Add(fiesta, new DateOnly(2024, 3, 1), 3000.00m);

        var all = await _totals.GetAllAsync(year: 2026);

        Assert.Equal((100.00m, 150.00m, (int?)1000), (all[golf].CostInYear, all[golf].TotalCost, all[golf].LatestOdometer));
        Assert.Equal((0m, 0m, (int?)null), (all[zoe].CostInYear, all[zoe].TotalCost, all[zoe].LatestOdometer));
        Assert.Equal((0m, 3000.00m), (all[fiesta].CostInYear, all[fiesta].TotalCost));
    }

    [Fact]
    public async Task Editing_and_deleting_entries_update_the_totals()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var kept = await Add(golf, new DateOnly(2026, 3, 1), 100.00m);
        var removed = await Add(golf, new DateOnly(2026, 4, 1), 40.00m);

        await _entries.UpdateAsync(kept, new EntryInput
        {
            Date = new DateOnly(2025, 3, 1),
            Category = EntryCategory.Other,
            Title = "Cost",
            Amount = 80.00m,
        });
        await _entries.DeleteAsync(removed);

        var totals = await _totals.GetAsync(golf, year: 2026);
        Assert.Equal(0m, totals.CostInYear);
        Assert.Equal(80.00m, totals.TotalCost);
    }
}
