using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

/// <summary>Quantity and Full tank on Fuel / Charging entries (SPEC §2.2).</summary>
public sealed class FuelEntryTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private EntryService _entries = null!;
    private int _golf;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _golf = await _scope.ServiceProvider.GetRequiredService<CarService>().CreateAsync(new CarInput { Name = "Golf" });
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private static EntryInput Fill(EntryCategory category = EntryCategory.FuelCharging, decimal? quantity = 41.46m, bool fullTank = true) => new()
    {
        Date = new DateOnly(2026, 12, 8),
        Category = category,
        Title = "Full tank",
        Amount = 74.21m,
        Quantity = quantity,
        IsFullTank = fullTank,
    };

    [Fact]
    public void A_new_input_is_a_full_tank()
    {
        Assert.True(new EntryInput().IsFullTank);
    }

    [Fact]
    public async Task A_fuel_entry_stores_quantity_and_full_tank()
    {
        var id = await _entries.AddAsync(_golf, Fill(quantity: 20.5m, fullTank: false));

        var entry = await _entries.GetAsync(id);

        Assert.Equal(20.5m, entry?.Quantity);
        Assert.False(entry?.IsFullTank);
        var input = EntryInput.From(entry!);
        Assert.Equal(20.5m, input.Quantity);
        Assert.False(input.IsFullTank);
    }

    [Fact]
    public async Task Other_categories_drop_quantity_and_full_tank()
    {
        var id = await _entries.AddAsync(_golf, Fill(category: EntryCategory.Repair, quantity: 5m));

        var entry = await _entries.GetAsync(id);

        Assert.Null(entry?.Quantity);
        Assert.Null(entry?.IsFullTank);
        Assert.True(EntryInput.From(entry!).IsFullTank);
    }

    [Fact]
    public async Task Changing_a_fuel_entry_to_another_category_drops_its_quantity()
    {
        var id = await _entries.AddAsync(_golf, Fill());

        await _entries.UpdateAsync(id, Fill(category: EntryCategory.Other));

        Assert.Null((await _entries.GetAsync(id))?.Quantity);
    }

    [Fact]
    public async Task A_negative_quantity_is_rejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _entries.AddAsync(_golf, Fill(quantity: -1m)));
    }

    [Fact]
    public async Task Timeline_rows_carry_the_cars_quantity_unit()
    {
        var cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        var zoe = await cars.CreateAsync(new CarInput { Name = "Zoe", FuelType = FuelType.Electric });
        await _entries.AddAsync(zoe, Fill());
        await _entries.AddAsync(_golf, Fill());
        var timeline = _scope.ServiceProvider.GetRequiredService<TimelineService>();

        Assert.Equal(QuantityUnit.Kilowatthours, Assert.Single((await timeline.GetAsync(zoe)).Entries).QuantityUnit);
        Assert.Equal(QuantityUnit.Litres, Assert.Single((await timeline.GetAsync(_golf)).Entries).QuantityUnit);
    }
}
