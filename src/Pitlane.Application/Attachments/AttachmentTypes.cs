using System.ComponentModel.DataAnnotations;

namespace Pitlane.Application.Attachments;

/// <summary>Which files may be attached (SPEC §2.4): PDF, JPEG, PNG, WebP and HEIC, at most 20 MB each.</summary>
public static class AttachmentTypes
{
    public const long MaxSizeBytes = 20L * 1024 * 1024;

    public const string Pdf = "application/pdf";
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string WebP = "image/webp";
    public const string Heic = "image/heic";

    /// <summary>For the file picker's <c>accept</c> attribute.</summary>
    public const string Accept = ".pdf,.jpg,.jpeg,.png,.webp,.heic,application/pdf,image/jpeg,image/png,image/webp,image/heic";

    // The type is decided by the file extension: browsers report HEIC (and sometimes others) inconsistently.
    private static readonly Dictionary<string, string> ContentTypesByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = Pdf,
        [".jpg"] = Jpeg,
        [".jpeg"] = Jpeg,
        [".png"] = Png,
        [".webp"] = WebP,
        [".heic"] = Heic,
    };

    private static readonly Dictionary<string, string> ExtensionsByContentType = new()
    {
        [Pdf] = ".pdf",
        [Jpeg] = ".jpg",
        [Png] = ".png",
        [WebP] = ".webp",
        [Heic] = ".heic",
    };

    /// <summary>Returns why the file can't be attached, or <c>null</c> if it can.</summary>
    public static string? Problem(string fileName, long sizeBytes)
    {
        if (!TryGetContentType(fileName, out _))
        {
            return $"{fileName} can't be attached. Choose a PDF, JPEG, PNG, WebP or HEIC file.";
        }

        if (sizeBytes > MaxSizeBytes)
        {
            return TooLarge(fileName, MaxSizeBytes);
        }

        return null;
    }

    /// <summary>The message for a file over the size limit, e.g. "receipt.pdf is larger than 20 MB. …".</summary>
    public static string TooLarge(string file, long maxBytes) =>
        $"{file} is larger than {maxBytes / (1024 * 1024)} MB. Choose a smaller file.";

    /// <exception cref="ValidationException">The file type is not allowed or the file is larger than <see cref="MaxSizeBytes"/>.</exception>
    public static string Validate(string fileName, long sizeBytes)
    {
        if (Problem(fileName, sizeBytes) is { } problem)
        {
            throw new ValidationException(problem);
        }

        TryGetContentType(fileName, out var contentType);
        return contentType;
    }

    public static bool TryGetContentType(string fileName, out string contentType) =>
        ContentTypesByExtension.TryGetValue(Path.GetExtension(fileName), out contentType!);

    /// <summary>The extension a stored file gets for this content type.</summary>
    public static string ExtensionFor(string contentType) => ExtensionsByContentType[contentType];

    public static bool HasThumbnail(string contentType) => contentType is Jpeg or Png or WebP;

    public static bool IsDownloadOnly(string contentType) => contentType == Heic;
}
