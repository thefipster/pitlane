using Pitlane.Application.Export;

namespace Pitlane.Web.Export;

/// <summary>
/// The CSV download behind the rail's "Export CSV" link. Like every other endpoint it sits behind the app's
/// fallback authorization policy, so it needs a login when <c>PITLANE_PASSWORD</c> is set.
/// </summary>
public static class CsvExportEndpoints
{
    /// <summary>URL of the export download.</summary>
    public const string Url = "export";

    public static IEndpointRouteBuilder MapPitlaneCsvExport(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/" + Url, async (CsvExportService export, TimeProvider clock, HttpContext http, CancellationToken cancellationToken) =>
        {
            var bytes = await export.ExportAsync(cancellationToken);
            var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(bytes, CsvExportService.ContentType + "; charset=utf-8", CsvExportService.FileName(today));
        });

        return endpoints;
    }
}
