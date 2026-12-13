using Pitlane.Application.Attachments;

namespace Pitlane.Tests.Attachments;

public sealed class AttachmentStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "pitlane-tests", Guid.NewGuid().ToString("N"), "attachments");

    public void Dispose()
    {
        var parent = Path.GetDirectoryName(_root)!;
        if (Directory.Exists(parent))
        {
            Directory.Delete(parent, recursive: true);
        }
    }

    [Theory]
    [InlineData("../pitlane.db")]
    [InlineData("1/../../pitlane.db")]
    [InlineData("..\\pitlane.db")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("")]
    public void Paths_outside_the_attachments_folder_are_refused(string storagePath)
    {
        var store = new AttachmentStore(_root);

        Assert.Throws<ArgumentException>(() => store.ResolvePath(storagePath));
        Assert.Throws<ArgumentException>(() => store.OpenRead(storagePath));
        Assert.Throws<ArgumentException>(() => store.Delete(storagePath));
    }

    [Fact]
    public async Task Saved_files_land_in_the_cars_folder_inside_the_attachments_folder()
    {
        var store = new AttachmentStore(_root);

        var storagePath = await store.SaveAsync(7, ".pdf", new MemoryStream([1, 2, 3]), maxBytes: 10);

        var fullPath = store.ResolvePath(storagePath);
        Assert.StartsWith(Path.Combine(Path.GetFullPath(_root), "7") + Path.DirectorySeparatorChar, fullPath);
        Assert.EndsWith(".pdf", fullPath);
        Assert.Equal([1, 2, 3], await File.ReadAllBytesAsync(fullPath));
    }
}
