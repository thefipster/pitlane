using System.Net;

namespace Pitlane.Tests.Web;

public sealed class CsvExportEndpointTests
{
    [Fact]
    public async Task Export_is_downloaded_as_a_dated_CSV_file()
    {
        await using var app = new PitlaneWebFactory(password: null);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync("/export");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Matches(@"^pitlane-export-\d{4}-\d{2}-\d{2}\.csv$", response.Content.Headers.ContentDisposition?.FileNameStar);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes.Take(3));
    }

    [Fact]
    public async Task With_a_password_the_export_needs_a_login()
    {
        await using var app = new PitlaneWebFactory("pit stop 42");
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync("/export");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/login", response.Headers.Location?.ToString());
    }
}
