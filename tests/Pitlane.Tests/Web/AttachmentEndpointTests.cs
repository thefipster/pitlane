using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Attachments;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;

namespace Pitlane.Tests.Web;

public sealed class AttachmentEndpointTests
{
    private static async Task<Attachment> SeedAsync(PitlaneWebFactory app, string fileName, byte[] content)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var car = await scope.ServiceProvider.GetRequiredService<CarService>().CreateAsync(new CarInput { Name = "Golf" });
        var entry = await scope.ServiceProvider.GetRequiredService<EntryService>().AddAsync(car, new EntryInput
        {
            Date = new DateOnly(2026, 12, 8),
            Category = EntryCategory.Repair,
            Title = "Brakes",
            Amount = 420m,
        });
        return await scope.ServiceProvider.GetRequiredService<AttachmentService>()
            .AddAsync(entry, fileName, content.Length, new MemoryStream(content));
    }

    [Theory]
    [InlineData("receipt.jpg", "image/jpeg")]
    [InlineData("invoice.pdf", "application/pdf")]
    public async Task Images_and_PDFs_are_served_inline(string fileName, string contentType)
    {
        await using var app = new PitlaneWebFactory(password: null);
        var attachment = await SeedAsync(app, fileName, [1, 2, 3]);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync($"/attachments/{attachment.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("inline", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(fileName, response.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal([1, 2, 3], await response.Content.ReadAsByteArrayAsync());
        Assert.Contains("nosniff", response.Headers.GetValues("X-Content-Type-Options"));
    }

    [Fact]
    public async Task HEIC_is_download_only()
    {
        await using var app = new PitlaneWebFactory(password: null);
        var attachment = await SeedAsync(app, "IMG_0042.heic", [1, 2, 3]);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync($"/attachments/{attachment.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("IMG_0042.heic", response.Content.Headers.ContentDisposition?.FileNameStar);
    }

    [Fact]
    public async Task Any_attachment_can_be_requested_as_a_download()
    {
        await using var app = new PitlaneWebFactory(password: null);
        var attachment = await SeedAsync(app, "receipt.png", [1, 2, 3]);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync($"/attachments/{attachment.Id}?download=true");

        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
    }

    [Theory]
    [InlineData("/attachments/9999")]
    [InlineData("/attachments/..%2Fpitlane.db")]
    [InlineData("/attachments/../pitlane.db")]
    public async Task Unknown_attachments_are_not_found(string path)
    {
        await using var app = new PitlaneWebFactory(password: null);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task With_a_password_attachments_need_a_login()
    {
        await using var app = new PitlaneWebFactory("pit stop 42");
        var attachment = await SeedAsync(app, "receipt.jpg", [1, 2, 3]);
        var client = app.CreateNonRedirectingClient();

        var response = await client.GetAsync($"/attachments/{attachment.Id}");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Attachment_files_are_kept_next_to_the_database()
    {
        await using var app = new PitlaneWebFactory(password: null);
        var attachment = await SeedAsync(app, "receipt.jpg", [1, 2, 3]);

        var store = app.Services.GetRequiredService<AttachmentStore>();

        Assert.Equal(Path.Combine(app.DataDirectory, "attachments"), store.RootDirectory);
        Assert.True(File.Exists(Path.Combine(app.DataDirectory, "attachments", attachment.StoragePath)));
    }
}
