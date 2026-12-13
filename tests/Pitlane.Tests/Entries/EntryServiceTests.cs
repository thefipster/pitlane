using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Entries;

public sealed class EntryServiceTests : IAsyncLifetime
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

    private static EntryInput Input(
        string date = "2026-12-08",
        EntryCategory? category = EntryCategory.FuelCharging,
        string? title = "Full tank",
        decimal? amount = 74.21m,
        int? odometer = null,
        string? notes = null) => new()
        {
            Date = DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture),
            Category = category,
            Title = title,
            Amount = amount,
            Odometer = odometer,
            Notes = notes,
        };

    [Fact]
    public async Task Adding_an_entry_stores_all_its_fields()
    {
        var id = await _entries.AddAsync(_golf, Input(
            date: "2026-09-12", category: EntryCategory.Inspection, title: "Main inspection, failed",
            amount: 138.50m, odometer: 86120, notes: "Brakes worn"));

        var entry = await _entries.GetAsync(id);

        Assert.NotNull(entry);
        Assert.Equal(_golf, entry.CarId);
        Assert.Equal(new DateOnly(2026, 9, 12), entry.Date);
        Assert.Equal(EntryCategory.Inspection, entry.Category);
        Assert.Equal("Main inspection, failed", entry.Title);
        Assert.Equal(138.50m, entry.Amount);
        Assert.Equal(86120, entry.Odometer);
        Assert.Equal("Brakes worn", entry.Notes);
    }

    public static TheoryData<string, EntryInput> IncompleteInputs => new()
    {
        { "no date", new EntryInput { Category = EntryCategory.Tax, Title = "Vehicle tax", Amount = 140m } },
        { "no category", new EntryInput { Date = new DateOnly(2026, 4, 1), Title = "Vehicle tax", Amount = 140m } },
        { "no amount", new EntryInput { Date = new DateOnly(2026, 4, 1), Category = EntryCategory.Tax, Title = "Vehicle tax" } },
    };

    [Theory]
    [MemberData(nameof(IncompleteInputs))]
    public async Task Entries_without_date_category_or_amount_are_rejected(string _, EntryInput input)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _entries.AddAsync(_golf, input));

        Assert.Empty((await _timeline.GetAsync(_golf)).Entries);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_entry_without_a_title_is_saved_untitled(string? title)
    {
        var id = await _entries.AddAsync(_golf, Input(category: EntryCategory.Tax, title: title, amount: 140m));

        Assert.Null((await _entries.GetAsync(id))?.Title);
    }

    [Fact]
    public async Task Clearing_the_title_of_an_entry_leaves_it_untitled()
    {
        var id = await _entries.AddAsync(_golf, Input(title: "Full tank"));

        await _entries.UpdateAsync(id, Input(title: " "));

        Assert.Null((await _entries.GetAsync(id))?.Title);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-250.00")]
    public async Task Zero_and_negative_amounts_are_accepted(string amount)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        var id = await _entries.AddAsync(_golf, Input(category: EntryCategory.Insurance, title: "Refund", amount: value));

        Assert.Equal(value, (await _entries.GetAsync(id))?.Amount);
    }

    [Fact]
    public async Task Editing_an_entry_moves_it_on_the_timeline_and_updates_the_totals()
    {
        await _entries.AddAsync(_golf, Input(date: "2026-12-08", title: "Full tank", amount: 74.21m));
        var id = await _entries.AddAsync(_golf, Input(date: "2026-12-01", title: "Full tank", amount: 70.00m));

        await _entries.UpdateAsync(id, Input(
            date: "2026-11-28", category: EntryCategory.Repair, title: "Wiper blades", amount: 25.50m, odometer: 87000, notes: "Front"));

        var entry = await _entries.GetAsync(id);
        Assert.NotNull(entry);
        Assert.Equal(new DateOnly(2026, 11, 28), entry.Date);
        Assert.Equal(EntryCategory.Repair, entry.Category);
        Assert.Equal("Wiper blades", entry.Title);
        Assert.Equal(25.50m, entry.Amount);
        Assert.Equal(87000, entry.Odometer);
        Assert.Equal("Front", entry.Notes);

        var months = Assert.Single((await _timeline.GetAsync(_golf)).Years).Months;
        Assert.Equal([(12, 74.21m), (11, 25.50m)], months.Select(m => (m.Month, m.Total)));
    }

    [Fact]
    public async Task Editing_an_entry_to_be_incomplete_is_rejected()
    {
        var id = await _entries.AddAsync(_golf, Input(title: "Full tank"));

        await Assert.ThrowsAsync<ValidationException>(() => _entries.UpdateAsync(id, Input(title: "Half tank", amount: null)));

        Assert.Equal("Full tank", (await _entries.GetAsync(id))?.Title);
    }

    [Fact]
    public async Task Titles_longer_than_200_characters_are_rejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _entries.AddAsync(_golf, Input(title: new string('x', EntryInput.TitleMaxLength + 1))));
    }

    [Fact]
    public async Task Deleting_an_entry_removes_it_from_the_timeline_and_the_totals()
    {
        await _entries.AddAsync(_golf, Input(date: "2026-12-08", amount: 74.21m));
        var id = await _entries.AddAsync(_golf, Input(date: "2026-12-01", amount: 70.00m));

        await _entries.DeleteAsync(id);

        Assert.Null(await _entries.GetAsync(id));
        var month = Assert.Single(Assert.Single((await _timeline.GetAsync(_golf)).Years).Months);
        Assert.Equal(74.21m, month.Total);
        Assert.Single(month.Rows);
    }

    [Fact]
    public async Task Editing_or_deleting_a_missing_entry_fails()
    {
        await Assert.ThrowsAsync<EntryNotFoundException>(() => _entries.UpdateAsync(999, Input()));
        await Assert.ThrowsAsync<EntryNotFoundException>(() => _entries.DeleteAsync(999));
    }

    [Fact]
    public async Task Every_change_is_announced_with_the_car()
    {
        var announced = new List<int>();
        _entries.Changed += announced.Add;

        var id = await _entries.AddAsync(_golf, Input());
        await _entries.UpdateAsync(id, Input(title: "Half tank"));
        await _entries.DeleteAsync(id);

        Assert.Equal([_golf, _golf, _golf], announced);
    }

    [Fact]
    public async Task Adding_an_entry_to_a_missing_car_fails()
    {
        await Assert.ThrowsAsync<CarNotFoundException>(() => _entries.AddAsync(999, Input()));
    }
}
