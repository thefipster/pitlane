using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Attachments;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Attachments;

public sealed class AttachmentServiceTests : IAsyncLifetime
{
    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private AttachmentService _attachments = null!;
    private int _golf;
    private int _tank;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _attachments = _scope.ServiceProvider.GetRequiredService<AttachmentService>();
        _golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        _tank = await AddEntryAsync(_golf);
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private Task<int> AddEntryAsync(int carId) => _entries.AddAsync(carId, new EntryInput
    {
        Date = new DateOnly(2026, 12, 8),
        Category = EntryCategory.FuelCharging,
        Title = "Full tank",
        Amount = 74.21m,
    });

    private static MemoryStream Bytes(int length) => new(new byte[length]);

    private Task<Attachment> UploadAsync(int entryId, string fileName = "receipt.jpg", int length = 1234) =>
        _attachments.AddAsync(entryId, fileName, length, Bytes(length));

    private string FullPath(Attachment attachment) => Path.Combine(_database.AttachmentsDirectory, attachment.StoragePath);

    [Theory]
    [InlineData("notes.txt")]
    [InlineData("setup.exe")]
    [InlineData("no-extension")]
    public async Task Disallowed_file_types_are_rejected_with_a_clear_message(string fileName)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => UploadAsync(_tank, fileName));

        Assert.Contains("PDF, JPEG, PNG, WebP or HEIC", ex.Message);
        Assert.Empty(await _attachments.ListAsync(_tank));
    }

    [Fact]
    public async Task Files_over_20_MB_are_rejected_with_a_clear_message()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => UploadAsync(_tank, "scan.pdf", 20 * 1024 * 1024 + 1));

        Assert.Contains("larger than 20 MB", ex.Message);
        Assert.Empty(await _attachments.ListAsync(_tank));
    }

    [Fact]
    public async Task A_file_bigger_than_it_claims_is_rejected_and_nothing_is_left_on_disk()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            _attachments.AddAsync(_tank, "scan.pdf", sizeBytes: 10, Bytes(20 * 1024 * 1024 + 1)));

        Assert.Contains("larger than 20 MB", ex.Message);
        Assert.Empty(await _attachments.ListAsync(_tank));
        Assert.Empty(Directory.EnumerateFiles(_database.AttachmentsDirectory, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task A_file_of_exactly_20_MB_is_accepted()
    {
        var attachment = await UploadAsync(_tank, "scan.pdf", 20 * 1024 * 1024);

        Assert.Equal(20 * 1024 * 1024, attachment.SizeBytes);
    }

    [Theory]
    [InlineData("contract.PDF", "application/pdf", false, false)]
    [InlineData("receipt.jpg", "image/jpeg", true, false)]
    [InlineData("receipt.jpeg", "image/jpeg", true, false)]
    [InlineData("receipt.png", "image/png", true, false)]
    [InlineData("receipt.webp", "image/webp", true, false)]
    [InlineData("IMG_0042.heic", "image/heic", false, true)]
    public async Task Allowed_files_are_stored_with_their_metadata(string fileName, string contentType, bool thumbnail, bool downloadOnly)
    {
        var attachment = await UploadAsync(_tank, fileName, 1234);

        var stored = Assert.Single(await _attachments.ListAsync(_tank));
        Assert.Equal(attachment.Id, stored.Id);
        Assert.Equal(fileName, stored.OriginalFileName);
        Assert.Equal(contentType, stored.ContentType);
        Assert.Equal(1234, stored.SizeBytes);
        Assert.Equal(thumbnail, stored.HasThumbnail);
        Assert.Equal(downloadOnly, stored.IsDownloadOnly);
        Assert.Equal(1234, new FileInfo(FullPath(stored)).Length);
    }

    [Fact]
    public async Task Stored_file_names_are_generated_not_the_original_names()
    {
        var first = await UploadAsync(_tank, "receipt.jpg");
        var second = await UploadAsync(_tank, "receipt.jpg");

        Assert.DoesNotContain("receipt", first.StoragePath);
        Assert.NotEqual(first.StoragePath, second.StoragePath);
        Assert.True(File.Exists(FullPath(first)));
        Assert.True(File.Exists(FullPath(second)));
    }

    [Fact]
    public async Task Attaching_to_a_missing_entry_fails()
    {
        await Assert.ThrowsAsync<EntryNotFoundException>(() => UploadAsync(9999));
    }

    [Fact]
    public async Task Removing_an_attachment_deletes_its_file()
    {
        var keep = await UploadAsync(_tank, "keep.pdf");
        var remove = await UploadAsync(_tank, "remove.pdf");

        await _attachments.RemoveAsync(remove.Id);

        Assert.Equal([keep.Id], (await _attachments.ListAsync(_tank)).Select(a => a.Id));
        Assert.False(File.Exists(FullPath(remove)));
        Assert.True(File.Exists(FullPath(keep)));
    }

    [Fact]
    public async Task Deleting_an_entry_deletes_its_files_but_not_those_of_other_entries()
    {
        var other = await AddEntryAsync(_golf);
        var a = await UploadAsync(_tank, "a.pdf");
        var b = await UploadAsync(_tank, "b.png");
        var kept = await UploadAsync(other, "c.pdf");

        await _entries.DeleteAsync(_tank);

        Assert.False(File.Exists(FullPath(a)));
        Assert.False(File.Exists(FullPath(b)));
        Assert.True(File.Exists(FullPath(kept)));
        Assert.Empty(await _attachments.ListAsync(_tank));
    }

    [Fact]
    public async Task The_car_delete_hook_deletes_all_files_of_that_cars_entries_only()
    {
        var polo = await _cars.CreateAsync(new CarInput { Name = "Polo" });
        var poloEntry = await AddEntryAsync(polo);
        var golfFiles = new[] { await UploadAsync(_tank, "a.pdf"), await UploadAsync(await AddEntryAsync(_golf), "b.jpg") };
        var poloFile = await UploadAsync(poloEntry, "c.pdf");

        _attachments.DeleteCarFiles(_golf);

        Assert.All(golfFiles, f => Assert.False(File.Exists(FullPath(f))));
        Assert.True(File.Exists(FullPath(poloFile)));
    }

    [Fact]
    public async Task Opening_an_attachment_returns_its_content()
    {
        var attachment = await _attachments.AddAsync(_tank, "r.png", 3, new MemoryStream([1, 2, 3]));

        await using var stream = _attachments.OpenRead(attachment);
        var copy = new MemoryStream();
        await stream!.CopyToAsync(copy);

        Assert.Equal([1, 2, 3], copy.ToArray());
    }

    [Fact]
    public async Task Timeline_rows_carry_the_attachment_count()
    {
        var bare = await AddEntryAsync(_golf);
        await UploadAsync(_tank, "a.pdf");
        await UploadAsync(_tank, "b.jpg");

        var timeline = await _scope.ServiceProvider.GetRequiredService<TimelineService>().GetAsync(_golf);

        Assert.Equal(2, timeline.Entries.Single(r => r.Entry.Id == _tank).AttachmentCount);
        Assert.Equal(0, timeline.Entries.Single(r => r.Entry.Id == bare).AttachmentCount);
    }

    [Fact]
    public async Task Deleting_a_car_deletes_all_its_entries_files_but_not_other_cars_files()
    {
        var polo = await _cars.CreateAsync(new CarInput { Name = "Polo" });
        var golfFiles = new[] { await UploadAsync(_tank, "a.pdf"), await UploadAsync(await AddEntryAsync(_golf), "b.jpg") };
        var poloFile = await UploadAsync(await AddEntryAsync(polo), "c.pdf");

        await _cars.DeleteAsync(_golf, "Golf");

        Assert.All(golfFiles, f => Assert.False(File.Exists(FullPath(f))));
        Assert.False(Directory.Exists(Path.GetDirectoryName(FullPath(golfFiles[0]))));
        Assert.True(File.Exists(FullPath(poloFile)));
    }

    [Fact]
    public async Task A_car_delete_that_is_not_confirmed_keeps_the_files()
    {
        var file = await UploadAsync(_tank, "a.pdf");

        await Assert.ThrowsAsync<ValidationException>(() => _cars.DeleteAsync(_golf, "Polo"));

        Assert.True(File.Exists(FullPath(file)));
    }

    [Fact]
    public async Task A_duplicated_entry_starts_without_attachments()
    {
        await UploadAsync(_tank, "a.pdf");
        var original = (await _entries.GetAsync(_tank))!;

        var copy = await _entries.AddAsync(_golf, EntryInput.DuplicateOf(original, new DateOnly(2026, 12, 13)));

        Assert.Empty(await _attachments.ListAsync(copy));
        Assert.Single(await _attachments.ListAsync(_tank));
    }
}
