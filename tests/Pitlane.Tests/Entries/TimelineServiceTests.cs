using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

public sealed class TimelineServiceTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private TimelineService _timeline = null!;
    private int _golf;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _timeline = _scope.ServiceProvider.GetRequiredService<TimelineService>();
        _golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private Task<int> Add(int carId, int year, int month, int day, string title, decimal amount,
        EntryCategory category = EntryCategory.FuelCharging) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = new DateOnly(year, month, day),
            Category = category,
            Title = title,
            Amount = amount,
        });

    [Fact]
    public async Task A_car_without_entries_has_an_empty_timeline()
    {
        var timeline = await _timeline.GetAsync(_golf);

        Assert.Empty(timeline.Years);
        Assert.Empty(timeline.Entries);
    }

    [Fact]
    public async Task Entries_are_grouped_by_year_and_month_newest_first_with_month_totals()
    {
        await Add(_golf, 2025, 12, 20, "Winter tyres", 480.00m, EntryCategory.Maintenance);
        await Add(_golf, 2026, 9, 12, "Main inspection, failed", 138.50m, EntryCategory.Inspection);
        await Add(_golf, 2026, 12, 8, "Full tank", 74.21m);
        await Add(_golf, 2026, 9, 24, "Full tank", 70.12m);
        await Add(_golf, 2026, 9, 19, "Front brake discs", 412.80m, EntryCategory.Repair);

        var timeline = await _timeline.GetAsync(_golf);

        Assert.Equal([2026, 2025], timeline.Years.Select(y => y.Year));
        var year2026 = timeline.Years[0];
        Assert.Equal([12, 9], year2026.Months.Select(m => m.Month));
        Assert.Equal(74.21m, year2026.Months[0].Total);
        Assert.Equal(621.42m, year2026.Months[1].Total);
        Assert.Equal(695.63m, year2026.Total);
        Assert.Equal(
            ["Full tank", "Front brake discs", "Main inspection, failed"],
            year2026.Months[1].Rows.Select(r => r.Entry.Title));
        Assert.Equal(480.00m, Assert.Single(timeline.Years[1].Months).Total);
        Assert.Equal(
            [new DateOnly(2026, 12, 8), new DateOnly(2026, 9, 24), new DateOnly(2026, 9, 19), new DateOnly(2026, 9, 12), new DateOnly(2025, 12, 20)],
            timeline.Entries.Select(r => r.Entry.Date));
    }

    [Fact]
    public async Task Entries_on_the_same_day_show_the_one_added_last_first()
    {
        await Add(_golf, 2026, 5, 3, "Car wash", 12m, EntryCategory.Other);
        await Add(_golf, 2026, 5, 3, "Full tank", 60m);

        var timeline = await _timeline.GetAsync(_golf);

        Assert.Equal(["Full tank", "Car wash"], timeline.Entries.Select(r => r.Entry.Title));
    }

    [Fact]
    public async Task Credits_reduce_the_month_total()
    {
        await Add(_golf, 2026, 3, 1, "Insurance", 420.00m, EntryCategory.Insurance);
        var refund = await Add(_golf, 2026, 3, 15, "Insurance refund", -120.00m, EntryCategory.Insurance);

        var timeline = await _timeline.GetAsync(_golf);

        Assert.Equal(300.00m, Assert.Single(Assert.Single(timeline.Years).Months).Total);
        Assert.True(Assert.Single(timeline.Entries, r => r.Entry.Id == refund).IsCredit);
    }

    [Fact]
    public async Task The_timeline_only_shows_the_cars_own_entries()
    {
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });
        await Add(_golf, 2026, 1, 1, "Golf tank", 60m);
        await Add(zoe, 2026, 1, 2, "Zoe charge", 15m);

        var timeline = await _timeline.GetAsync(_golf);

        Assert.Equal(["Golf tank"], timeline.Entries.Select(r => r.Entry.Title));
    }

    [Fact]
    public async Task Filtering_by_a_category_shows_only_that_categorys_entries_and_their_totals()
    {
        await Add(_golf, 2026, 4, 2, "Full tank", 70m);
        await Add(_golf, 2026, 4, 9, "Oil change", 120m, EntryCategory.Maintenance);
        await Add(_golf, 2026, 2, 1, "Full tank", 65m);
        await Add(_golf, 2025, 11, 5, "Tyre swap", 40m, EntryCategory.Maintenance);

        var timeline = await _timeline.GetAsync(_golf, EntryCategory.FuelCharging);

        Assert.Equal([new DateOnly(2026, 4, 2), new DateOnly(2026, 2, 1)], timeline.Entries.Select(r => r.Entry.Date));
        var year = Assert.Single(timeline.Years);
        Assert.Equal(135m, year.Total);
        Assert.Equal(70m, year.Months[0].Total);
    }

    [Fact]
    public async Task Without_a_category_filter_the_timeline_shows_all_categories()
    {
        await Add(_golf, 2026, 4, 2, "Full tank", 70m);
        await Add(_golf, 2026, 4, 9, "Oil change", 120m, EntryCategory.Maintenance);

        var timeline = await _timeline.GetAsync(_golf, category: null);

        Assert.Equal(["Oil change", "Full tank"], timeline.Entries.Select(r => r.Entry.Title));
    }
}
