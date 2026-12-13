using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Attachments;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>
/// Adds, edits and deletes entries. Each call uses its own short-lived <see cref="PitlaneDbContext"/>.
/// </summary>
public sealed class EntryService(IDbContextFactory<PitlaneDbContext> dbFactory, AttachmentStore attachmentFiles)
{
    /// <summary>Raised with the car id after an entry of that car is added, edited or deleted, so pages can refresh.</summary>
    public event Action<int>? Changed;

    /// <summary>Adds an entry to a car and returns its id.</summary>
    /// <exception cref="ValidationException">The input is invalid, e.g. the amount is missing.</exception>
    /// <exception cref="CarNotFoundException">There is no car with this id.</exception>
    public async Task<int> AddAsync(int carId, EntryInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        if (!await db.Set<Car>().AnyAsync(c => c.Id == carId, cancellationToken))
        {
            throw new CarNotFoundException(carId);
        }

        await ValidateFollowUpAsync(db, carId, entryId: null, input.FollowsEntryId, cancellationToken);

        var entry = new Entry { CarId = carId };
        Apply(input, entry);
        db.Set<Entry>().Add(entry);
        await db.SaveChangesAsync(cancellationToken);

        Changed?.Invoke(carId);
        return entry.Id;
    }

    /// <summary>Replaces the editable fields of an entry. The entry stays on its car.</summary>
    /// <exception cref="ValidationException">The input is invalid, e.g. the amount is missing.</exception>
    /// <exception cref="EntryNotFoundException">There is no entry with this id.</exception>
    public async Task UpdateAsync(int id, EntryInput input, CancellationToken cancellationToken = default)
    {
        Validate(input);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entry = await FindAsync(db, id, cancellationToken);
        await ValidateFollowUpAsync(db, entry.CarId, entry.Id, input.FollowsEntryId, cancellationToken);
        Apply(input, entry);
        await db.SaveChangesAsync(cancellationToken);

        Changed?.Invoke(entry.CarId);
    }

    /// <summary>Deletes an entry and its attachment files. Its follow-ups are kept and unlinked (SPEC §2.3).</summary>
    /// <exception cref="EntryNotFoundException">There is no entry with this id.</exception>
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entry = await FindAsync(db, id, cancellationToken);
        var files = await db.Set<Attachment>().Where(a => a.EntryId == id).Select(a => a.StoragePath).ToListAsync(cancellationToken);
        db.Set<Entry>().Remove(entry);
        await db.SaveChangesAsync(cancellationToken);

        // Files go only once the rows are gone (cascade), so a failed delete never leaves rows without files.
        foreach (var file in files)
        {
            attachmentFiles.Delete(file);
        }

        Changed?.Invoke(entry.CarId);
    }

    private static async Task<Entry> FindAsync(PitlaneDbContext db, int id, CancellationToken cancellationToken) =>
        await db.Set<Entry>().SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw new EntryNotFoundException(id);

    /// <summary>Returns the entry, or <c>null</c> if there is none with this id.</summary>
    public async Task<Entry?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Set<Entry>().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    private static void Validate(EntryInput input)
    {
        Validator.ValidateObject(input, new ValidationContext(input), validateAllProperties: true);
    }

    /// <summary>
    /// Checks a follow-up link (SPEC §2.3): the target must exist, belong to the same car and must not
    /// (transitively) follow the entry itself.
    /// </summary>
    private static async Task ValidateFollowUpAsync(
        PitlaneDbContext db, int carId, int? entryId, int? followsEntryId, CancellationToken cancellationToken)
    {
        if (followsEntryId is not { } targetId)
        {
            return;
        }

        // The links of one car are few; load them all and walk up from the target in memory.
        var links = await db.Set<Entry>().AsNoTracking()
            .Where(e => e.CarId == carId)
            .Select(e => new { e.Id, e.FollowsEntryId })
            .ToDictionaryAsync(e => e.Id, e => e.FollowsEntryId, cancellationToken);

        if (!links.ContainsKey(targetId))
        {
            throw FollowUpError("An entry can only follow up on another entry of the same car.");
        }

        var visited = new HashSet<int>();
        for (int? current = targetId; current is { } id && visited.Add(id); current = links.GetValueOrDefault(id))
        {
            if (id == entryId)
            {
                throw FollowUpError("An entry can't follow up on itself or on one of its own follow-ups.");
            }
        }
    }

    private static ValidationException FollowUpError(string message) =>
        new(new ValidationResult(message, [nameof(EntryInput.FollowsEntryId)]), null, null);

    private static void Apply(EntryInput input, Entry entry)
    {
        entry.Date = input.Date!.Value;
        entry.Category = input.Category!.Value;
        entry.Title = string.IsNullOrWhiteSpace(input.Title) ? null : input.Title.Trim();
        entry.Amount = input.Amount!.Value;
        entry.Odometer = input.Odometer;
        entry.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        entry.FollowsEntryId = input.FollowsEntryId;
        entry.NextDueDate = entry.Category == EntryCategory.Inspection ? input.NextDueDate : null;

        var isFuel = entry.Category == EntryCategory.FuelCharging;
        entry.Quantity = isFuel ? input.Quantity : null;
        entry.IsFullTank = isFuel ? input.IsFullTank : null;
    }
}
