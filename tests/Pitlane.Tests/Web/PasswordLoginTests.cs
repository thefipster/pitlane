using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Pitlane.Tests.Web;

public partial class PasswordLoginTests
{
    private const string Password = "pit stop 42";

    [Fact]
    public async Task Without_a_password_pages_are_reachable_without_logging_in()
    {
        await using var app = new PitlaneWebFactory(password: null);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Without_a_password_the_login_page_sends_you_home()
    {
        await using var app = new PitlaneWebFactory(password: null);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync("/login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("http://localhost/", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/design-check")]
    [InlineData("/no-such-page")]
    public async Task With_a_password_pages_redirect_to_the_login_page(string path)
    {
        await using var app = new PitlaneWebFactory(Password);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/login?ReturnUrl=", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task With_a_password_non_page_endpoints_are_protected_too()
    {
        // The Blazor hub stands in for any minimal-API endpoint (attachment download, CSV export):
        // the fallback policy covers every endpoint that doesn't explicitly opt out.
        await using var app = new PitlaneWebFactory(Password);
        var client = app.CreateNonRedirectingClient();

        var response = await client.PostAsync("/_blazor/negotiate?negotiateVersion=1", content: null);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task The_login_page_and_its_stylesheet_are_reachable_without_logging_in()
    {
        await using var app = new PitlaneWebFactory(Password);
        var client = app.CreateNonRedirectingClient();

        var page = await client.GetAsync("/login");
        var stylesheet = await client.GetAsync("/app.css");

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("type=\"password\"", await page.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, stylesheet.StatusCode);
    }

    [Fact]
    public async Task A_wrong_password_shows_an_error_and_does_not_log_in()
    {
        await using var app = new PitlaneWebFactory(Password);
        var client = app.CreateNonRedirectingClient();

        var response = await PostLoginAsync(client, "/login", "wrong");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Wrong password", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/")).StatusCode);
    }

    [Fact]
    public async Task The_right_password_logs_in_with_a_long_lived_cookie_and_returns_to_the_requested_page()
    {
        await using var app = new PitlaneWebFactory(Password);
        var client = app.CreateNonRedirectingClient();

        var response = await PostLoginAsync(client, "/login?ReturnUrl=%2Fdesign-check", Password);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("http://localhost/design-check", response.Headers.Location?.ToString());

        // Persistent (has an expiry) so it survives browser restarts, and lives for months.
        var authCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(".Pitlane.Auth="));
        var expires = DateTimeOffset.Parse(ExpiresAttribute().Match(authCookie).Groups[1].Value, CultureInfo.InvariantCulture);
        Assert.True(expires > DateTimeOffset.UtcNow.AddDays(300), authCookie);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    public async Task Login_never_redirects_off_site(string returnUrl)
    {
        await using var app = new PitlaneWebFactory(Password);
        var client = app.CreateNonRedirectingClient();

        var response = await PostLoginAsync(client, "/login?ReturnUrl=" + Uri.EscapeDataString(returnUrl), Password);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("http://localhost/", response.Headers.Location?.ToString());
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string url, string password)
    {
        var form = await client.GetStringAsync(url);
        var token = AntiforgeryField().Match(form).Groups[1].Value;
        var handler = HandlerField().Match(form).Groups[1].Value;

        return await client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["_handler"] = handler,
            ["Password"] = password,
        }));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryField();

    [GeneratedRegex("name=\"_handler\" value=\"([^\"]+)\"")]
    private static partial Regex HandlerField();

    [GeneratedRegex("expires=([^;]+)", RegexOptions.IgnoreCase)]
    private static partial Regex ExpiresAttribute();
}
