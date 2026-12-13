using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

public sealed class InspectionDueServiceTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private EntryService _entries = null!;
    private InspectionDueService _due = null!;
    private int _golf;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _due = _scope.ServiceProvider.GetRequiredService<InspectionDueService>();
        _golf = await _scope.ServiceProvider.GetRequiredService<CarService>().CreateAsync(new CarInput { Name = "Golf" });
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private Task<int> Add(int carId, DateOnly date, EntryCategory category, DateOnly? nextDue = null) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = date,
            Category = category,
            Title = "Entry",
            Amount = 100m,
            NextDueDate = nextDue,
        });

    [Fact]
    public async Task The_due_date_comes_from_the_latest_inspection()
    {
        await Add(_golf, new DateOnly(2024, 9, 10), EntryCategory.Inspection, new DateOnly(2026, 9, 1));
        await Add(_golf, new DateOnly(2026, 9, 26), EntryCategory.Inspection, new DateOnly(2028, 9, 1));
        await Add(_golf, new DateOnly(2026, 9, 12), EntryCategory.Inspection, new DateOnly(2026, 10, 1));
        await Add(_golf, new DateOnly(2026, 12, 8), EntryCategory.FuelCharging);

        Assert.Equal(new DateOnly(2028, 9, 1), await _due.GetAsync(_golf));
    }

    [Fact]
    public async Task There_is_no_due_date_when_the_latest_inspection_has_none()
    {
        await Add(_golf, new DateOnly(2024, 9, 10), EntryCategory.Inspection, new DateOnly(2026, 9, 1));
        await Add(_golf, new DateOnly(2026, 9, 12), EntryCategory.Inspection);

        Assert.Null(await _due.GetAsync(_golf));
    }

    [Fact]
    public async Task A_car_without_inspections_has_no_due_date()
    {
        await Add(_golf, new DateOnly(2026, 12, 8), EntryCategory.FuelCharging);

        Assert.Null(await _due.GetAsync(_golf));
    }

    [Fact]
    public async Task Only_inspection_entries_keep_a_next_due_date()
    {
        var fuel = await Add(_golf, new DateOnly(2026, 12, 8), EntryCategory.FuelCharging, new DateOnly(2028, 9, 1));
        var inspection = await Add(_golf, new DateOnly(2026, 9, 26), EntryCategory.Inspection, new DateOnly(2028, 9, 1));

        Assert.Null((await _entries.GetAsync(fuel))!.NextDueDate);
        Assert.Equal(new DateOnly(2028, 9, 1), (await _entries.GetAsync(inspection))!.NextDueDate);
    }

    [Fact]
    public async Task Another_cars_inspection_does_not_count()
    {
        var zoe = await _scope.ServiceProvider.GetRequiredService<CarService>().CreateAsync(new CarInput { Name = "Zoe" });
        await Add(zoe, new DateOnly(2026, 9, 26), EntryCategory.Inspection, new DateOnly(2028, 9, 1));

        Assert.Null(await _due.GetAsync(_golf));
    }
}
