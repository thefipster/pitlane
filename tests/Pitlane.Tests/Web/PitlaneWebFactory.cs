using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pitlane.Tests.Web;

/// <summary>Hosts the real web app in memory against a throwaway database folder, optionally with <c>PITLANE_PASSWORD</c>.</summary>
public sealed class PitlaneWebFactory(string? password) : WebApplicationFactory<Program>
{
    private readonly string _dataDirectory = Path.Combine(Path.GetTempPath(), "pitlane-tests", Guid.NewGuid().ToString("N"));

    /// <summary>The throwaway folder holding the database (and, next to it, the attachments).</summary>
    public string DataDirectory => _dataDirectory;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("PITLANE_DB_PATH", Path.Combine(_dataDirectory, "pitlane.db"));
        builder.UseSetting("PITLANE_PASSWORD", password ?? string.Empty);
    }

    public HttpClient CreateNonRedirectingClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            Directory.Delete(_dataDirectory, recursive: true);
        }
        catch (IOException)
        {
            // SQLite may still hold the file briefly; a leftover temp folder is harmless.
        }
    }
}
