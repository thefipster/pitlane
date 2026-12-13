using System.Globalization;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Pitlane.Application.Attachments;
using Pitlane.Application.Cars;
using Pitlane.Application.Entries;
using Pitlane.Application.Export;
using Pitlane.Tests.Persistence;

namespace Pitlane.Tests.Export;

public sealed class CsvExportServiceTests : IAsyncLifetime
{
    private const string Header =
        "entry_id;car;date;category;title;amount;odometer;quantity;full_tank;next_due;follows_entry_id;notes;attachments";

    private SqliteInMemoryDatabase _database = null!;
    private AsyncServiceScope _scope;
    private CarService _cars = null!;
    private EntryService _entries = null!;
    private CsvExportService _export = null!;

    public async Task InitializeAsync()
    {
        _database = await new SqliteInMemoryDatabase().MigrateAsync();
        _scope = _database.Services.CreateAsyncScope();
        _cars = _scope.ServiceProvider.GetRequiredService<CarService>();
        _entries = _scope.ServiceProvider.GetRequiredService<EntryService>();
        _export = _scope.ServiceProvider.GetRequiredService<CsvExportService>();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _database.DisposeAsync();
    }

    private async Task<string[]> ExportLinesAsync()
    {
        var bytes = await _export.ExportAsync();
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        return text.Split("\r\n");
    }

    [Fact]
    public async Task The_file_is_UTF8_with_a_BOM_and_starts_with_the_header()
    {
        var bytes = await _export.ExportAsync();

        Assert.Equal([0xEF, 0xBB, 0xBF], bytes.Take(3));
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Equal(Header + "\r\n", text);
    }

    [Fact]
    public async Task An_entry_is_one_row_with_ISO_date_and_decimal_point()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var id = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 3, 5),
            Category = EntryCategory.Repair,
            Title = "Brakes",
            Amount = 1234.5m,
            Odometer = 81200,
        });

        var lines = await ExportLinesAsync();

        Assert.Equal($"{id};Golf;2026-03-05;Repair;Brakes;1234.50;81200;;;;;;", lines[1]);
    }

    [Fact]
    public async Task An_untitled_entry_leaves_the_title_empty()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var id = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 4, 1),
            Category = EntryCategory.Tax,
            Amount = 140m,
        });

        var lines = await ExportLinesAsync();

        Assert.Equal($"{id};Golf;2026-04-01;Tax;;140.00;;;;;;;", lines[1]);
    }

    [Fact]
    public async Task Values_with_semicolons_quotes_or_line_breaks_are_quoted()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf; the \"blue\" one" });
        var id = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 3, 5),
            Category = EntryCategory.Other,
            Title = "Wash; wax",
            Amount = 10m,
            Notes = "line one\r\nline two",
        });

        var bytes = await _export.ExportAsync();
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

        Assert.Equal(
            Header + "\r\n" +
            $"{id};\"Golf; the \"\"blue\"\" one\";2026-03-05;Other;\"Wash; wax\";10.00;;;;;;\"line one\r\nline two\";\r\n",
            text);
    }

    [Fact]
    public async Task Fuel_inspection_and_follow_up_fields_are_exported_for_all_cars_including_archived()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var beetle = await _cars.CreateAsync(new CarInput { Name = "Beetle" });
        await _cars.ArchiveAsync(beetle);
        var fuel = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 1, 2),
            Category = EntryCategory.FuelCharging,
            Title = "Full tank",
            Amount = 74.21m,
            Quantity = 41.37m,
            IsFullTank = true,
        });
        var partial = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 2, 2),
            Category = EntryCategory.FuelCharging,
            Title = "Top-up",
            Amount = -5m,
            Quantity = 3m,
            IsFullTank = false,
            FollowsEntryId = fuel,
        });
        var inspection = await _entries.AddAsync(beetle, new EntryInput
        {
            Date = new DateOnly(2025, 6, 30),
            Category = EntryCategory.Inspection,
            Title = "TÜV",
            Amount = 139m,
            NextDueDate = new DateOnly(2027, 6, 30),
        });

        var lines = await ExportLinesAsync();

        Assert.Equal(
        [
            Header,
            $"{fuel};Golf;2026-01-02;Fuel / Charging;Full tank;74.21;;41.37;true;;;;",
            $"{partial};Golf;2026-02-02;Fuel / Charging;Top-up;-5.00;;3;false;;{fuel};;",
            $"{inspection};Beetle;2025-06-30;Inspection;TÜV;139.00;;;;2027-06-30;;;",
            "",
        ], lines);
    }

    [Fact]
    public async Task Attachment_file_names_are_pipe_separated_in_upload_order()
    {
        var attachments = _scope.ServiceProvider.GetRequiredService<AttachmentService>();
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var id = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 3, 5),
            Category = EntryCategory.Repair,
            Title = "Brakes",
            Amount = 420m,
        });
        await attachments.AddAsync(id, "invoice.pdf", 3, new MemoryStream([1, 2, 3]));
        await attachments.AddAsync(id, "photo; front.jpg", 3, new MemoryStream([1, 2, 3]));

        var lines = await ExportLinesAsync();

        Assert.Equal($"{id};Golf;2026-03-05;Repair;Brakes;420.00;;;;;;;\"invoice.pdf|photo; front.jpg\"", lines[1]);
    }

    [Fact]
    public async Task Text_that_a_spreadsheet_would_run_as_a_formula_is_prefixed_with_an_apostrophe()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "=HYPERLINK(\"x\")" });
        var id = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 3, 5),
            Category = EntryCategory.Other,
            Title = "+SUM(A1)",
            Amount = -12.5m,
            Notes = "@cmd",
        });
        var dashed = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 3, 6),
            Category = EntryCategory.Other,
            Title = "-1+2",
            Amount = 0m,
        });
        var attachments = _scope.ServiceProvider.GetRequiredService<AttachmentService>();
        await attachments.AddAsync(id, "\tinvoice.pdf", 3, new MemoryStream([1, 2, 3]));
        await attachments.AddAsync(dashed, "\rphoto.jpg", 3, new MemoryStream([1, 2, 3]));

        var lines = await ExportLinesAsync();

        Assert.Equal($"{id};\"'=HYPERLINK(\"\"x\"\")\";2026-03-05;Other;'+SUM(A1);-12.50;;;;;;'@cmd;'\tinvoice.pdf", lines[1]);
        Assert.StartsWith($"{dashed};\"'=HYPERLINK(\"\"x\"\")\";2026-03-06;Other;'-1+2;0.00;;;;;;;\"'\rphoto.jpg\"", string.Join("\r\n", lines[2..]));
    }

    [Fact]
    public async Task Numbers_and_dates_ignore_the_current_culture()
    {
        var golf = await _cars.CreateAsync(new CarInput { Name = "Golf" });
        var id = await _entries.AddAsync(golf, new EntryInput
        {
            Date = new DateOnly(2026, 3, 5),
            Category = EntryCategory.FuelCharging,
            Title = "Full tank",
            Amount = 1234.56m,
            Odometer = 123456,
            Quantity = 41.37m,
        });

        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var lines = await ExportLinesAsync();

            Assert.Equal($"{id};Golf;2026-03-05;Fuel / Charging;Full tank;1234.56;123456;41.37;true;;;;", lines[1]);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
