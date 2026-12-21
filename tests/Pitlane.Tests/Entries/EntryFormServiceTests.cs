using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

/// <summary>What the entry form shows while typing: unit, last odometer, odometer warning, price check.</summary>
public sealed class EntryFormServiceTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private EntryFormService _form = null!;
    private int _golf;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _form = _scope.ServiceProvider.GetRequiredService<EntryFormService>();
        _golf = await _cars.CreateAsync(new CarInput { Name = "Golf", FuelType = FuelType.Petrol });
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private static DateOnly D(int month, int day) => new(2026, month, day);

    private Task<int> Add(DateOnly date, int? odometer = null, decimal amount = 70m, decimal? quantity = null,
        EntryCategory category = EntryCategory.FuelCharging, int? carId = null) =>
        _entries.AddAsync(carId ?? _golf, new EntryInput
        {
            Date = date,
            Category = category,
            Title = "Entry",
            Amount = amount,
            Odometer = odometer,
            Quantity = quantity,
        });

    private async Task<EntryFormContext> Context(int? editing = null) =>
        await _form.GetAsync(_golf, editing) ?? throw new InvalidOperationException("No context");

    [Fact]
    public async Task A_missing_car_has_no_context()
    {
        Assert.Null(await _form.GetAsync(999));
    }

    [Fact]
    public async Task The_unit_comes_from_the_cars_fuel_type()
    {
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe", FuelType = FuelType.Electric });

        Assert.Equal(QuantityUnit.Litres, (await Context()).Unit);
        Assert.Equal(QuantityUnit.Kilowatthours, (await _form.GetAsync(zoe))?.Unit);
    }

    [Fact]
    public async Task The_last_odometer_is_that_of_the_newest_entry_that_logged_one()
    {
        await Add(D(12, 8), odometer: 87412);
        await Add(D(11, 2), odometer: 87900);
        await Add(D(12, 10));

        Assert.Equal(87412, (await Context()).LastOdometer);
    }

    [Fact]
    public async Task An_odometer_lower_than_an_earlier_entrys_gets_a_warning_naming_that_entry()
    {
        await Add(D(12, 8), odometer: 87412);

        var warning = (await Context()).CheckOdometer(D(12, 13), 87142);

        Assert.Equal(new OdometerWarning(87412, D(12, 8)), warning);
    }

    [Theory]
    [InlineData(87412)]
    [InlineData(88000)]
    [InlineData(null)]
    public async Task An_equal_higher_or_missing_odometer_gets_no_warning(int? odometer)
    {
        await Add(D(12, 8), odometer: 87412);

        Assert.Null((await Context()).CheckOdometer(D(12, 13), odometer));
    }

    [Fact]
    public async Task Later_entries_and_other_cars_do_not_count()
    {
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });
        await Add(D(12, 8), odometer: 99000, carId: zoe);
        await Add(D(12, 20), odometer: 90000);

        Assert.Null((await Context()).CheckOdometer(D(12, 13), 87142));
    }

    [Fact]
    public async Task The_warning_names_the_highest_earlier_odometer()
    {
        await Add(D(9, 1), odometer: 86000);
        await Add(D(11, 1), odometer: 87500);
        await Add(D(12, 1), odometer: 87300);

        Assert.Equal(new OdometerWarning(87500, D(11, 1)), (await Context()).CheckOdometer(D(12, 13), 87142));
    }

    [Fact]
    public async Task An_entry_on_the_same_day_counts_as_earlier_for_a_new_entry()
    {
        await Add(D(12, 13), odometer: 87412);

        Assert.NotNull((await Context()).CheckOdometer(D(12, 13), 87142));
    }

    [Fact]
    public async Task When_editing_the_entry_itself_and_later_same_day_entries_do_not_count()
    {
        var edited = await Add(D(12, 13), odometer: 87000);
        await Add(D(12, 13), odometer: 87412);

        var context = await Context(edited);

        Assert.Null(context.CheckOdometer(D(12, 13), 86900));
    }

    [Fact]
    public async Task The_price_check_compares_with_the_previous_fuel_entry()
    {
        await Add(D(11, 2), amount: 70m, quantity: 40m);    // 1,75
        await Add(D(12, 8), amount: 71.6m, quantity: 40m);  // 1,79
        await Add(D(12, 9), amount: 120m, category: EntryCategory.Repair);
        await Add(D(12, 20), amount: 100m, quantity: 40m);  // later: ignored

        var check = (await Context()).CheckFuelPrice(D(12, 13), 72.40m, 40.12m);

        Assert.NotNull(check);
        Assert.Equal(1.80m, check.PricePerUnit);
        Assert.Equal(1.79m, check.PreviousPricePerUnit);
        Assert.Equal(0.01m, check.Difference);
    }

    [Fact]
    public async Task The_first_fill_has_a_price_but_nothing_to_compare_with()
    {
        await Add(D(11, 2), amount: 70m);

        var check = (await Context()).CheckFuelPrice(D(12, 13), 72.40m, 40m);

        Assert.Equal(1.81m, check?.PricePerUnit);
        Assert.Null(check?.PreviousPricePerUnit);
        Assert.Null(check?.Difference);
    }

    [Theory]
    [InlineData(null, "40")]
    [InlineData("72.40", null)]
    [InlineData("72.40", "0")]
    [InlineData("0", "40")]
    [InlineData("-5", "40")]
    public async Task Without_a_positive_amount_and_quantity_there_is_no_price(string? amount, string? quantity)
    {
        static decimal? Parse(string? s) => s is null ? null : decimal.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Null((await Context()).CheckFuelPrice(D(12, 13), Parse(amount), Parse(quantity)));
    }
}
