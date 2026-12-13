using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Cars;

/// <summary>
/// Creates, edits, lists and archives cars. Each call uses its own short-lived <see cref="PitlaneDbContext"/>,
/// so a long-lived instance (one per Blazor circuit) never serves stale data.
/// </summary>
public sealed class CarService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    /// <summary>Raised after any car is created, edited, archived or un-archived, so the side rail and lists can refresh.</summary>
    public event Action? Changed;

    /// <summary>Creates a car and returns its id.</summary>
    /// <exception cref="ValidationException">The input is invalid, e.g. the name is missing.</exception>
    public async Task<int> CreateAsync(CarInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);
        var car = new Car { Name = "" };
        Apply(input, car);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Set<Car>().Add(car);
        await db.SaveChangesAsync(cancellationToken);

        Changed?.Invoke();
        return car.Id;
    }

    /// <summary>Replaces the editable fields of a car.</summary>
    /// <exception cref="ValidationException">The input is invalid, e.g. the name is missing.</exception>
    /// <exception cref="CarNotFoundException">There is no car with this id.</exception>
    public async Task UpdateAsync(int id, CarInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var car = await FindAsync(db, id, cancellationToken);
        Apply(input, car);
        await db.SaveChangesAsync(cancellationToken);

        Changed?.Invoke();
    }

    /// <summary>Hides the car from the default car list and the side rail. All its data stays.</summary>
    /// <exception cref="CarNotFoundException">There is no car with this id.</exception>
    public Task ArchiveAsync(int id, CancellationToken cancellationToken = default) =>
        SetArchivedAsync(id, true, cancellationToken);

    /// <summary>Brings an archived car back into the default car list and the side rail.</summary>
    /// <exception cref="CarNotFoundException">There is no car with this id.</exception>
    public Task UnarchiveAsync(int id, CancellationToken cancellationToken = default) =>
        SetArchivedAsync(id, false, cancellationToken);

    private async Task SetArchivedAsync(int id, bool archived, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var car = await FindAsync(db, id, cancellationToken);
        car.IsArchived = archived;
        await db.SaveChangesAsync(cancellationToken);

        Changed?.Invoke();
    }

    /// <summary>Returns the car, or <c>null</c> if there is none with this id.</summary>
    public async Task<Car?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Set<Car>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    /// <summary>Lists cars ordered by name; archived cars only when <paramref name="includeArchived"/> is set.</summary>
    public async Task<IReadOnlyList<Car>> ListAsync(bool includeArchived, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var cars = await db.Set<Car>().AsNoTracking()
            .Where(c => includeArchived || !c.IsArchived)
            .ToListAsync(cancellationToken);
        return cars.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(c => c.Id).ToList();
    }

    private static async Task<Car> FindAsync(PitlaneDbContext db, int id, CancellationToken cancellationToken) =>
        await db.Set<Car>().SingleOrDefaultAsync(c => c.Id == id, cancellationToken) ?? throw new CarNotFoundException(id);

    private static void Validate(CarInput input)
    {
        Validator.ValidateObject(input, new ValidationContext(input), validateAllProperties: true);
    }

    private static void Apply(CarInput input, Car car)
    {
        car.Name = input.Name!.Trim();
        car.Make = Clean(input.Make);
        car.Model = Clean(input.Model);
        car.Year = input.Year;
        car.LicensePlate = Clean(input.LicensePlate);
        car.Vin = Clean(input.Vin);
        car.FuelType = input.FuelType;
        car.Notes = Clean(input.Notes);
        car.SaleDate = input.SaleDate;
        car.SalePrice = input.SalePrice;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
