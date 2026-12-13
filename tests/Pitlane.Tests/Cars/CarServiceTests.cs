using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Cars;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Cars;

public sealed class CarServiceTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Fact]
    public async Task Creating_a_car_stores_all_its_fields()
    {
        var id = await _cars.CreateAsync(new CarInput
        {
            Name = "Golf",
            Make = "Volkswagen",
            Model = "Golf VII",
            Year = 2017,
            LicensePlate = "B-GO 1234",
            Vin = "WVWZZZAUZHW000001",
            FuelType = FuelType.Petrol,
            Notes = "Bought used",
            SaleDate = new DateOnly(2026, 11, 2),
            SalePrice = 9500.50m,
        });

        var car = await _cars.GetAsync(id);

        Assert.NotNull(car);
        Assert.Equal("Golf", car.Name);
        Assert.Equal("Volkswagen", car.Make);
        Assert.Equal("Golf VII", car.Model);
        Assert.Equal(2017, car.Year);
        Assert.Equal("B-GO 1234", car.LicensePlate);
        Assert.Equal("WVWZZZAUZHW000001", car.Vin);
        Assert.Equal(FuelType.Petrol, car.FuelType);
        Assert.Equal("Bought used", car.Notes);
        Assert.Equal(new DateOnly(2026, 11, 2), car.SaleDate);
        Assert.Equal(9500.50m, car.SalePrice);
        Assert.False(car.IsArchived);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Creating_a_car_without_a_name_is_rejected(string? name)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _cars.CreateAsync(new CarInput { Name = name, Make = "Renault" }));

        Assert.Empty(await _cars.ListAsync(includeArchived: true));
    }

    [Fact]
    public async Task A_name_is_the_only_required_field()
    {
        var id = await _cars.CreateAsync(new CarInput { Name = "Zoe" });

        var car = await _cars.GetAsync(id);

        Assert.NotNull(car);
        Assert.Equal("Zoe", car.Name);
        Assert.Null(car.Make);
        Assert.Null(car.Model);
        Assert.Null(car.Year);
        Assert.Null(car.LicensePlate);
        Assert.Null(car.Vin);
        Assert.Null(car.FuelType);
        Assert.Null(car.Notes);
        Assert.Null(car.SaleDate);
        Assert.Null(car.SalePrice);
    }

    [Fact]
    public async Task Editing_a_car_replaces_its_fields()
    {
        var id = await _cars.CreateAsync(new CarInput { Name = "Golf", Make = "VW", LicensePlate = "B-GO 1234" });

        await _cars.UpdateAsync(id, new CarInput
        {
            Name = "Fiesta",
            Make = "Ford",
            Year = 2012,
            FuelType = FuelType.Diesel,
            SaleDate = new DateOnly(2025, 3, 14),
            SalePrice = 3200m,
        });

        var car = await _cars.GetAsync(id);
        Assert.NotNull(car);
        Assert.Equal("Fiesta", car.Name);
        Assert.Equal("Ford", car.Make);
        Assert.Equal(2012, car.Year);
        Assert.Null(car.LicensePlate);
        Assert.Equal(FuelType.Diesel, car.FuelType);
        Assert.Equal(new DateOnly(2025, 3, 14), car.SaleDate);
        Assert.Equal(3200m, car.SalePrice);
    }

    [Fact]
    public async Task Editing_a_car_to_have_no_name_is_rejected()
    {
        var id = await _cars.CreateAsync(new CarInput { Name = "Golf" });

        await Assert.ThrowsAsync<ValidationException>(() => _cars.UpdateAsync(id, new CarInput { Name = "" }));

        Assert.Equal("Golf", (await _cars.GetAsync(id))?.Name);
    }

    [Fact]
    public async Task Editing_a_missing_car_fails()
    {
        await Assert.ThrowsAsync<CarNotFoundException>(() => _cars.UpdateAsync(999, new CarInput { Name = "Golf" }));
    }

    [Fact]
    public async Task Archiving_hides_a_car_from_the_default_list_but_keeps_its_data()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var fiesta = await _cars.CreateAsync(new CarInput
        {
            Name = "Fiesta",
            Make = "Ford",
            LicensePlate = "B-FI 42",
            SaleDate = new DateOnly(2025, 3, 14),
            SalePrice = 3200m,
        });

        await _cars.ArchiveAsync(fiesta);

        Assert.Equal(["Golf"], (await _cars.ListAsync(includeArchived: false)).Select(c => c.Name));
        var all = await _cars.ListAsync(includeArchived: true);
        Assert.Equal(["Fiesta", "Golf"], all.Select(c => c.Name));
        var archived = Assert.Single(all, c => c.Id == fiesta);
        Assert.True(archived.IsArchived);
        Assert.Equal("Ford", archived.Make);
        Assert.Equal("B-FI 42", archived.LicensePlate);
        Assert.Equal(new DateOnly(2025, 3, 14), archived.SaleDate);
        Assert.Equal(3200m, archived.SalePrice);
        Assert.False((await _cars.GetAsync(golf))?.IsArchived);
    }

    [Fact]
    public async Task Unarchiving_restores_a_car_to_the_default_list()
    {
        var id = await _cars.CreateAsync(new CarInput { Name = "Fiesta" });
        await _cars.ArchiveAsync(id);

        await _cars.UnarchiveAsync(id);

        var car = Assert.Single(await _cars.ListAsync(includeArchived: false));
        Assert.Equal("Fiesta", car.Name);
        Assert.False(car.IsArchived);
    }

    [Fact]
    public async Task Editing_an_archived_car_keeps_it_archived()
    {
        var id = await _cars.CreateAsync(new CarInput { Name = "Fiesta" });
        await _cars.ArchiveAsync(id);

        await _cars.UpdateAsync(id, new CarInput { Name = "Fiesta ST" });

        Assert.True((await _cars.GetAsync(id))?.IsArchived);
    }

    [Fact]
    public async Task Archiving_a_missing_car_fails()
    {
        await Assert.ThrowsAsync<CarNotFoundException>(() => _cars.ArchiveAsync(999));
        await Assert.ThrowsAsync<CarNotFoundException>(() => _cars.UnarchiveAsync(999));
    }

    [Fact]
    public async Task Every_change_is_announced()
    {
        var announcements = 0;
        _cars.Changed += () => announcements++;

        var id = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        await _cars.UpdateAsync(id, new CarInput { Name = "Golf GTI" });
        await _cars.ArchiveAsync(id);
        await _cars.UnarchiveAsync(id);

        Assert.Equal(4, announcements);
    }

    [Fact]
    public async Task New_cars_are_listed_by_name()
    {
        await _cars.CreateAsync(new CarInput { Name = "Zoe" });
        await _cars.CreateAsync(new CarInput { Name = "Golf" });

        var cars = await _cars.ListAsync(includeArchived: false);

        Assert.Equal(["Golf", "Zoe"], cars.Select(c => c.Name));
    }
}
