using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Entries;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Attachments;

/// <summary>Attaches files to entries, lists and removes them. Files go to the <see cref="AttachmentStore"/>, metadata to the database.</summary>
public sealed class AttachmentService(IDbContextFactory<PitlaneDbContext> dbFactory, AttachmentStore store, TimeProvider clock)
{
    /// <summary>Stores a file and attaches it to the entry.</summary>
    /// <param name="sizeBytes">The size the client reported; the content is checked against the limit as well.</param>
    /// <exception cref="ValidationException">Not a PDF, JPEG, PNG, WebP or HEIC file, or larger than <see cref="AttachmentTypes.MaxSizeBytes"/>.</exception>
    /// <exception cref="EntryNotFoundException">There is no entry with this id.</exception>
    public async Task<Attachment> AddAsync(int entryId, string fileName, long sizeBytes, Stream content, CancellationToken cancellationToken = default)
    {
        var contentType = AttachmentTypes.Validate(fileName, sizeBytes);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var carId = await db.Set<Entry>().Where(e => e.Id == entryId).Select(e => (int?)e.CarId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new EntryNotFoundException(entryId);

        var storagePath = await store.SaveAsync(carId, AttachmentTypes.ExtensionFor(contentType), content, AttachmentTypes.MaxSizeBytes, cancellationToken);
        var attachment = new Attachment
        {
            EntryId = entryId,
            OriginalFileName = Path.GetFileName(fileName),
            ContentType = contentType,
            SizeBytes = new FileInfo(store.ResolvePath(storagePath)).Length,
            StoragePath = storagePath,
            UploadedAt = clock.GetUtcNow().UtcDateTime,
        };

        try
        {
            db.Set<Attachment>().Add(attachment);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            store.Delete(storagePath);
            throw;
        }

        return attachment;
    }

    /// <summary>The entry's attachments, oldest first.</summary>
    public async Task<IReadOnlyList<Attachment>> ListAsync(int entryId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Set<Attachment>().AsNoTracking()
            .Where(a => a.EntryId == entryId)
            .OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Returns the attachment, or <c>null</c> if there is none with this id.</summary>
    public async Task<Attachment?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Set<Attachment>().AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    /// <summary>Opens the attachment's file, or returns <c>null</c> if the file is missing.</summary>
    public Stream? OpenRead(Attachment attachment) => store.OpenRead(attachment.StoragePath);

    /// <summary>Removes the attachment and deletes its file. Removing one that is already gone does nothing.</summary>
    public async Task RemoveAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var attachment = await db.Set<Attachment>().SingleOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (attachment is null)
        {
            return;
        }

        db.Set<Attachment>().Remove(attachment);
        await db.SaveChangesAsync(cancellationToken);
        store.Delete(attachment.StoragePath);
    }

    /// <summary>
    /// Deletes all attachment files of a car (call after the car is deleted; its rows go with it by cascade).
    /// This is the hook for car deletion.
    /// </summary>
    public void DeleteCarFiles(int carId) => store.DeleteCarFiles(carId);
}
