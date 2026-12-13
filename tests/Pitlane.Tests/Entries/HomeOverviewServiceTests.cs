using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Application.Formatting;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

public sealed class HomeOverviewServiceTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private HomeOverviewService _overview = null!;
    private readonly PitlaneFormatter _format = PitlaneFormatter.Create("EUR", "de-DE");

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _overview = _scope.ServiceProvider.GetRequiredService<HomeOverviewService>();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private Task<int> Add(int carId, DateOnly date, decimal amount) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = date,
            Category = EntryCategory.Other,
            Title = "Cost",
            Amount = amount,
        });

    [Fact]
    public async Task Each_car_gets_twelve_months_of_this_years_spend_with_credits_netted()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await Add(golf, new DateOnly(2025, 12, 31), 999.00m);
        await Add(golf, new DateOnly(2026, 1, 15), 100.00m);
        await Add(golf, new DateOnly(2026, 1, 20), 20.50m);
        await Add(golf, new DateOnly(2026, 9, 3), 600.00m);
        await Add(golf, new DateOnly(2026, 9, 30), -50.00m);
        await Add(golf, new DateOnly(2026, 12, 1), 74.21m);

        var overview = await _overview.GetAsync(Today);

        decimal[] expected = [120.50m, 0, 0, 0, 0, 0, 0, 0, 550.00m, 0, 0, 74.21m];
        Assert.Equal(expected, overview.MonthlySpend[golf]);
        Assert.Equal(2026, overview.Year);
        Assert.Equal(12, overview.CurrentMonth);
    }

    [Fact]
    public async Task Cars_without_entries_get_an_empty_strip()
    {
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });

        var overview = await _overview.GetAsync(Today);

        Assert.Equal(new decimal[12], overview.MonthlySpend[zoe]);
    }

    [Fact]
    public async Task The_year_total_sums_this_years_entries_of_non_archived_cars_only()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });
        var fiesta = await _cars.CreateAsync(new CarInput { Name = "Fiesta" });
        await _cars.ArchiveAsync(fiesta);
        await Add(golf, new DateOnly(2026, 3, 1), 4000.00m);
        await Add(golf, new DateOnly(2025, 3, 1), 999.00m);
        await Add(zoe, new DateOnly(2026, 11, 2), 227.15m);
        await Add(fiesta, new DateOnly(2026, 2, 1), 500.00m);

        var overview = await _overview.GetAsync(Today);

        Assert.Equal(4227.15m, overview.SpentThisYear);
        Assert.Equal(2, overview.ActiveCarCount);
        Assert.Equal("4.227,15 € spent in 2026 across two cars.", overview.Summary(_format));
    }

    [Fact]
    public async Task The_summary_reads_naturally_for_one_car_and_for_no_spend()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });

        var empty = await _overview.GetAsync(Today);
        await Add(golf, new DateOnly(2026, 5, 5), 80.00m);
        var one = await _overview.GetAsync(Today);

        Assert.Equal("Nothing spent in 2026 yet.", empty.Summary(_format));
        Assert.Equal("80,00 € spent in 2026 on one car.", one.Summary(_format));
    }

    [Fact]
    public async Task The_summary_is_empty_when_there_are_no_active_cars()
    {
        var fiesta = await _cars.CreateAsync(new CarInput { Name = "Fiesta" });
        await _cars.ArchiveAsync(fiesta);

        var overview = await _overview.GetAsync(Today);

        Assert.Null(overview.Summary(_format));
    }

    [Theory]
    [InlineData(400, 800, 50)]
    [InlineData(800, 800, 100)]
    [InlineData(0, 800, 3)]
    [InlineData(-40, 800, 3)]
    [InlineData(1, 800, 3)]
    [InlineData(0, 0, 3)]
    public void Bars_scale_against_the_largest_month_with_a_visible_minimum(decimal value, decimal max, double expected)
    {
        Assert.Equal(expected, HomeOverview.BarHeightPercent(value, max));
    }

    [Fact]
    public async Task Bars_share_one_scale_across_active_cars()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });
        await Add(golf, new DateOnly(2026, 9, 1), 800.00m);
        await Add(zoe, new DateOnly(2026, 4, 1), 200.00m);

        var overview = await _overview.GetAsync(Today);

        Assert.Equal(800.00m, overview.LargestMonth);
    }
}
