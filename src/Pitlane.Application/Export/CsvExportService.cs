using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Attachments;
using Pitlane.Application.Entries;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Export;

/// <summary>
/// Exports every entry of every car (archived included) as one CSV file: semicolon-separated, UTF-8 with BOM,
/// ISO dates and a decimal point, independent of the configured culture.
/// </summary>
public sealed class CsvExportService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    public const string ContentType = "text/csv";

    private static readonly string[] Columns =
    [
        "entry_id", "car", "date", "category", "title", "amount", "odometer", "quantity",
        "full_tank", "next_due", "follows_entry_id", "notes", "attachments",
    ];

    /// <summary>The download name, e.g. <c>pitlane-export-2026-12-13.csv</c>.</summary>
    public static string FileName(DateOnly today) => $"pitlane-export-{Iso(today)}.csv";

    /// <summary>The whole export as file bytes, BOM included.</summary>
    public async Task<byte[]> ExportAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entries = await db.Set<Entry>().AsNoTracking().Include(e => e.Car).ToListAsync(cancellationToken);
        var attachments = (await db.Set<Attachment>().AsNoTracking().ToListAsync(cancellationToken))
            .OrderBy(a => a.Id)
            .ToLookup(a => a.EntryId, a => a.OriginalFileName);

        var csv = new StringBuilder();
        AppendRow(csv, Columns);
        foreach (var entry in entries.OrderBy(e => e.CarId).ThenBy(e => e.Date).ThenBy(e => e.Id))
        {
            AppendRow(csv,
            [
                Number<int>(entry.Id),
                Text(entry.Car?.Name),
                Iso(entry.Date),
                entry.Category.DisplayName(),
                Text(entry.Title),
                Amount(entry.Amount),
                Number(entry.Odometer),
                Quantity(entry.Quantity),
                entry.IsFullTank switch { true => "true", false => "false", null => null },
                entry.NextDueDate is { } due ? Iso(due) : null,
                Number(entry.FollowsEntryId),
                Text(entry.Notes),
                Text(string.Join('|', attachments[entry.Id])),
            ]);
        }

        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return [.. encoding.GetPreamble(), .. encoding.GetBytes(csv.ToString())];
    }

    private static void AppendRow(StringBuilder csv, IEnumerable<string?> fields)
    {
        csv.AppendJoin(';', fields.Select(Escape));
        csv.Append("\r\n");
    }

    /// <summary>Quotes a field that contains a separator, a quote or a line break, doubling inner quotes (RFC 4180).</summary>
    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.AsSpan().IndexOfAny(";\"\r\n") >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }

    /// <summary>
    /// Free text a spreadsheet would run as a formula (starting with <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, tab or
    /// carriage return) gets a leading apostrophe, so it opens as text. Only for text columns: numbers such as
    /// negative amounts stay as they are.
    /// </summary>
    private static string? Text(string? value) =>
        value is { Length: > 0 } && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Money with at least two decimals (SQLite does not keep the scale the amount was entered with).</summary>
    private static string Amount(decimal amount) => amount.ToString("0.00##########", CultureInfo.InvariantCulture);

    private static string? Quantity(decimal? quantity) => quantity?.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string? Number<T>(T? value) where T : struct, IFormattable =>
        value?.ToString(null, CultureInfo.InvariantCulture);
}
