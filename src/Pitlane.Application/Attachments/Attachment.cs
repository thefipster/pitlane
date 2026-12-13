using Pitlane.Application.Entries;

namespace Pitlane.Application.Attachments;

/// <summary>A receipt or document attached to an entry (SPEC §2.4). The file lives on disk; this is its metadata.</summary>
public class Attachment
{
    public int Id { get; set; }

    public int EntryId { get; set; }

    public Entry? Entry { get; set; }

    /// <summary>The name the file had when it was uploaded. Shown and offered as the download name only.</summary>
    public required string OriginalFileName { get; set; }

    public required string ContentType { get; set; }

    public long SizeBytes { get; set; }

    /// <summary>Generated path relative to the attachments folder, e.g. <c>3/9f2c….pdf</c> (car id / random name).</summary>
    public required string StoragePath { get; set; }

    public DateTime UploadedAt { get; set; }

    /// <summary>JPEG, PNG and WebP show a thumbnail.</summary>
    public bool HasThumbnail => AttachmentTypes.HasThumbnail(ContentType);

    /// <summary>HEIC can't be shown by most browsers, so it is only offered as a download.</summary>
    public bool IsDownloadOnly => AttachmentTypes.IsDownloadOnly(ContentType);
}
