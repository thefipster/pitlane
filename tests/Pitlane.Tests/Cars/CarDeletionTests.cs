using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Cars;

public sealed class CarDeletionTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private Task<int> AddEntryAsync(int carId, string title) => _entries.AddAsync(carId, new EntryInput
    {
        Date = new DateOnly(2026, 12, 8),
        Category = EntryCategory.FuelCharging,
        Title = title,
        Amount = 50m,
    });

    [Fact]
    public async Task Deleting_a_car_removes_the_car_and_all_its_entries()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var first = await AddEntryAsync(golf, "Full tank");
        var second = await AddEntryAsync(golf, "Oil change");

        await _cars.DeleteAsync(golf, confirmationName: "Golf");

        Assert.Null(await _cars.GetAsync(golf));
        Assert.Null(await _entries.GetAsync(first));
        Assert.Null(await _entries.GetAsync(second));
        Assert.Empty(await _cars.ListAsync(includeArchived: true));
    }

    [Fact]
    public async Task Deleting_a_car_leaves_other_cars_and_their_entries_alone()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var zoe = await _cars.CreateAsync(new CarInput { Name = "Zoe" });
        var zoeEntry = await AddEntryAsync(zoe, "Charging");

        await _cars.DeleteAsync(golf, confirmationName: "Golf");

        Assert.NotNull(await _cars.GetAsync(zoe));
        Assert.NotNull(await _entries.GetAsync(zoeEntry));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("golf")]
    [InlineData("Golf ")]
    [InlineData("Gol")]
    public async Task Deleting_a_car_without_typing_its_exact_name_is_rejected(string? typed)
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var entry = await AddEntryAsync(golf, "Full tank");

        await Assert.ThrowsAsync<ValidationException>(() => _cars.DeleteAsync(golf, typed));

        Assert.NotNull(await _cars.GetAsync(golf));
        Assert.NotNull(await _entries.GetAsync(entry));
    }

    [Theory]
    [InlineData("Golf", true)]
    [InlineData("golf", false)]
    [InlineData(" Golf", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void The_deletion_is_confirmed_only_by_the_exact_name(string? typed, bool confirmed)
    {
        Assert.Equal(confirmed, CarService.ConfirmsDeletion(new Car { Name = "Golf" }, typed));
    }

    [Fact]
    public async Task Deleting_a_car_that_does_not_exist_is_reported()
    {
        await Assert.ThrowsAsync<CarNotFoundException>(() => _cars.DeleteAsync(999, "Golf"));
    }

    [Fact]
    public async Task Deleting_a_car_raises_Changed_so_the_side_rail_refreshes()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var raised = 0;
        _cars.Changed += () => raised++;

        await _cars.DeleteAsync(golf, "Golf");

        Assert.Equal(1, raised);
    }
}
