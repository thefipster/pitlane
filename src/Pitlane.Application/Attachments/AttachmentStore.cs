using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Pitlane.Application.Attachments;

/// <summary>
/// The attachment files on disk (<c>/data/attachments/</c> in the container). Files are grouped in one folder per car
/// and get random names, never the uploaded name. Every path is checked to stay inside the attachments folder.
/// </summary>
public sealed class AttachmentStore(string rootDirectory)
{
    private readonly string _root = Path.GetFullPath(rootDirectory);

    public string RootDirectory => _root;

    /// <summary>Writes the content to a new generated file of the car and returns its storage path.</summary>
    /// <exception cref="ValidationException">The content is larger than <paramref name="maxBytes"/>; nothing is kept.</exception>
    public async Task<string> SaveAsync(int carId, string extension, Stream content, long maxBytes, CancellationToken cancellationToken = default)
    {
        var storagePath = $"{CarFolder(carId)}/{Guid.NewGuid():N}{extension}";
        var fullPath = ResolvePath(storagePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        try
        {
            await using var file = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var buffer = new byte[81920];
            long written = 0;
            int read;
            while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
            {
                written += read;
                if (written > maxBytes)
                {
                    throw new ValidationException("The file is larger than 20 MB. Choose a smaller file.");
                }

                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }
        catch
        {
            File.Delete(fullPath);
            throw;
        }

        return storagePath;
    }

    /// <summary>The absolute path of a stored file.</summary>
    /// <exception cref="ArgumentException">The path would point outside the attachments folder.</exception>
    public string ResolvePath(string storagePath)
    {
        if (string.IsNullOrWhiteSpace(storagePath) || Path.IsPathRooted(storagePath))
        {
            throw new ArgumentException("Not a storage path inside the attachments folder.", nameof(storagePath));
        }

        var fullPath = Path.GetFullPath(Path.Combine(_root, storagePath));
        if (!fullPath.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException("Not a storage path inside the attachments folder.", nameof(storagePath));
        }

        return fullPath;
    }

    /// <summary>Opens a stored file for reading, or returns <c>null</c> if it is missing.</summary>
    public Stream? OpenRead(string storagePath)
    {
        var fullPath = ResolvePath(storagePath);
        return File.Exists(fullPath)
            ? new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
    }

    /// <summary>Deletes a stored file; a file that is already gone is fine.</summary>
    public void Delete(string storagePath) => File.Delete(ResolvePath(storagePath));

    /// <summary>
    /// Deletes all attachment files of a car. Call it after the car (and with it its entries and attachment rows)
    /// is deleted from the database.
    /// </summary>
    public void DeleteCarFiles(int carId)
    {
        var folder = Path.Combine(_root, CarFolder(carId));
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string CarFolder(int carId) => carId.ToString(CultureInfo.InvariantCulture);
}
