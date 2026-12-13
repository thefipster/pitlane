using Microsoft.Net.Http.Headers;
using Pitlane.Application.Attachments;

namespace Pitlane.Web.Attachments;

/// <summary>
/// Serves attachment files. Files are looked up by attachment id only, never by a path from the request, and the
/// endpoint sits behind the app's fallback authorization policy like every other endpoint.
/// </summary>
public static class AttachmentEndpoints
{
    /// <summary>URL of an attachment: inline for images and PDFs, a download for HEIC or when <paramref name="download"/> is set.</summary>
    public static string Url(int attachmentId, bool download = false) =>
        download ? $"attachments/{attachmentId}?download=true" : $"attachments/{attachmentId}";

    public static IEndpointRouteBuilder MapPitlaneAttachments(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/attachments/{id:int}", async (int id, bool? download, AttachmentService attachments, HttpContext http, CancellationToken cancellationToken) =>
        {
            var attachment = await attachments.GetAsync(id, cancellationToken);
            var stream = attachment is null ? null : attachments.OpenRead(attachment);
            if (attachment is null || stream is null)
            {
                return Results.NotFound();
            }

            var disposition = new ContentDispositionHeaderValue(download == true || attachment.IsDownloadOnly ? "attachment" : "inline");
            disposition.SetHttpFileName(attachment.OriginalFileName);
            http.Response.Headers.ContentDisposition = disposition.ToString();
            http.Response.Headers.XContentTypeOptions = "nosniff";
            http.Response.Headers.CacheControl = "private, max-age=3600";

            return Results.Stream(stream, attachment.ContentType, enableRangeProcessing: true);
        });

        return endpoints;
    }
}
