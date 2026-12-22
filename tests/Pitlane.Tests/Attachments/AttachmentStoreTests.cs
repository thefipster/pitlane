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

    /// <summary>
    /// Escapes built with the running OS's own separators and roots, so every case really leaves the folder there
    /// (a backslash is a plain file-name character on Linux, a drive letter means nothing there).
    /// </summary>
    public static TheoryData<string> PathsOutsideTheFolder()
    {
        var separator = Path.DirectorySeparatorChar;
        var systemRoot = Path.GetPathRoot(Path.GetTempPath())!;
        var data = new TheoryData<string>
        {
            $"..{separator}pitlane.db",
            $"1{separator}..{separator}..{separator}pitlane.db",
            Path.Combine(systemRoot, "pitlane.db"),
            Path.Combine(Path.GetTempPath(), "pitlane.db"),
            "",
            " ",
        };
        if (OperatingSystem.IsWindows())
        {
            // The other separator Windows accepts; on Linux this would duplicate the first case.
            data.Add("../pitlane.db");
            data.Add(@"C:\Windows\win.ini");
            data.Add(@"\Windows\win.ini");
            data.Add("C:pitlane.db");
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(PathsOutsideTheFolder))]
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

    [Fact]
    public void A_backslash_on_linux_is_part_of_the_file_name_and_stays_inside_the_folder()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var store = new AttachmentStore(_root);

        var fullPath = store.ResolvePath("..\\pitlane.db");

        Assert.StartsWith(Path.GetFullPath(_root) + Path.DirectorySeparatorChar, fullPath);
    }
}
