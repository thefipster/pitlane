using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>
/// Loads what the entry form starts with: the pre-filled <see cref="EntryInput"/> and the
/// <see cref="EntryFormContext"/> it checks its input against while typing.
/// </summary>
public sealed class EntryFormService(IDbContextFactory<PitlaneDbContext> dbFactory, TimeProvider clock)
{
    /// <summary>
    /// The context for adding an entry to a car, or for editing <paramref name="editingEntryId"/>.
    /// Returns <c>null</c> if the car does not exist.
    /// </summary>
    public async Task<EntryFormContext?> GetAsync(int carId, int? editingEntryId = null, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await ContextAsync(db, carId, editingEntryId, cancellationToken);
    }

    /// <summary>
    /// The form for a new entry of a car: a copy of <paramref name="duplicateOf"/> dated today if that is one of
    /// the car's entries (SPEC "Duplicate entry"), else a full-tank Fuel / Charging entry dated today at the last
    /// known odometer (SPEC §3.2 quick entry). Returns <c>null</c> if the car does not exist.
    /// </summary>
    public async Task<EntryFormStart?> GetNewAsync(int carId, int? duplicateOf = null, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        if (await ContextAsync(db, carId, editingEntryId: null, cancellationToken) is not { } checks)
        {
            return null;
        }

        var today = clock.Today();
        var source = duplicateOf is { } id
            ? await db.Set<Entry>().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id && e.CarId == carId, cancellationToken)
            : null;
        var input = source is not null
            ? EntryInput.DuplicateOf(source, today)
            : new EntryInput
            {
                Date = today,
                Category = EntryCategory.FuelCharging,
                Odometer = checks.LastOdometer,
                IsFullTank = true,
            };

        return new EntryFormStart(input, checks);
    }

    /// <summary>
    /// The form for editing an entry, pre-filled with it. Returns <c>null</c> if the entry does not exist or
    /// belongs to another car than <paramref name="carId"/>.
    /// </summary>
    public async Task<EntryFormStart?> GetEditAsync(int carId, int entryId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entry = await db.Set<Entry>().AsNoTracking()
            .SingleOrDefaultAsync(e => e.Id == entryId && e.CarId == carId, cancellationToken);
        if (entry is null || await ContextAsync(db, carId, entryId, cancellationToken) is not { } checks)
        {
            return null;
        }

        return new EntryFormStart(EntryInput.From(entry), checks);
    }

    private static async Task<EntryFormContext?> ContextAsync(PitlaneDbContext db, int carId, int? editingEntryId, CancellationToken cancellationToken)
    {
        var car = await db.Set<Car>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == carId, cancellationToken);
        if (car is null)
        {
            return null;
        }

        var others = await db.Set<Entry>().AsNoTracking()
            .Where(e => e.CarId == carId && e.Id != editingEntryId)
            .ToListAsync(cancellationToken);

        return new EntryFormContext(car.FuelType.QuantityUnit(), editingEntryId, others);
    }
}

/// <summary>What the entry form starts with: the pre-filled input and the checks for it.</summary>
public sealed record EntryFormStart(EntryInput Input, EntryFormContext Checks);
