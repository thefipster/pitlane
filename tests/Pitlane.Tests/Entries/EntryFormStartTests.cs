using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;
using Pitlane.Tests.Support;

namespace Pitlane.Tests.Entries;

/// <summary>What the add and edit entry forms start with (SPEC §3.2 quick entry, "Duplicate entry").</summary>
public sealed class EntryFormStartTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private EntryService _entries = null!;
    private EntryFormService _forms = null!;
    private int _golf;
    private int _zoe;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase(new FixedClock(Today)).MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        var cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _forms = _scope.ServiceProvider.GetRequiredService<EntryFormService>();
        _golf = await cars.CreateAsync(new CarInput { Name = "Golf" });
        _zoe = await cars.CreateAsync(new CarInput { Name = "Zoe", FuelType = FuelType.Electric });
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private Task<int> Repair(int carId, int odometer) =>
        _entries.AddAsync(carId, new EntryInput
        {
            Date = new DateOnly(2026, 9, 19),
            Category = EntryCategory.Repair,
            Title = "Front brake discs",
            Amount = 412.80m,
            Odometer = odometer,
            Notes = "Both sides",
        });

    [Fact]
    public async Task A_new_entry_is_a_full_tank_fill_up_today_at_the_last_odometer()
    {
        await Repair(_golf, 48_200);

        var start = await _forms.GetNewAsync(_golf);

        Assert.NotNull(start);
        Assert.Equal(Today, start.Input.Date);
        Assert.Equal(EntryCategory.FuelCharging, start.Input.Category);
        Assert.Equal(48_200, start.Input.Odometer);
        Assert.True(start.Input.IsFullTank);
        Assert.Null(start.Input.Title);
        Assert.Equal(48_200, start.Checks.LastOdometer);
    }

    [Fact]
    public async Task A_new_entry_for_a_missing_car_has_no_form()
    {
        Assert.Null(await _forms.GetNewAsync(999));
    }

    [Fact]
    public async Task A_duplicate_copies_the_cars_entry_dated_today()
    {
        var repair = await Repair(_golf, 48_200);

        var start = await _forms.GetNewAsync(_golf, duplicateOf: repair);

        Assert.NotNull(start);
        Assert.Equal(Today, start.Input.Date);
        Assert.Equal(EntryCategory.Repair, start.Input.Category);
        Assert.Equal("Front brake discs", start.Input.Title);
        Assert.Equal(412.80m, start.Input.Amount);
        Assert.Equal("Both sides", start.Input.Notes);
    }

    [Fact]
    public async Task Duplicating_another_cars_entry_starts_a_plain_new_entry()
    {
        var zoeRepair = await Repair(_zoe, 9_000);

        var start = await _forms.GetNewAsync(_golf, duplicateOf: zoeRepair);

        Assert.NotNull(start);
        Assert.Equal(EntryCategory.FuelCharging, start.Input.Category);
        Assert.Null(start.Input.Title);
        Assert.Null(start.Input.Odometer);
    }

    [Fact]
    public async Task Editing_starts_from_the_stored_entry_checked_against_the_cars_other_entries()
    {
        await Repair(_golf, 40_000);
        var repair = await Repair(_golf, 48_200);

        var start = await _forms.GetEditAsync(_golf, repair);

        Assert.NotNull(start);
        Assert.Equal("Front brake discs", start.Input.Title);
        Assert.Equal(new DateOnly(2026, 9, 19), start.Input.Date);
        Assert.Equal(40_000, start.Checks.LastOdometer);
    }

    [Fact]
    public async Task An_entry_of_another_car_or_a_missing_entry_cannot_be_edited_under_this_car()
    {
        var zoeRepair = await Repair(_zoe, 9_000);

        Assert.Null(await _forms.GetEditAsync(_golf, zoeRepair));
        Assert.Null(await _forms.GetEditAsync(_golf, 999));
    }
}
