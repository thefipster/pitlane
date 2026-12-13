using Microsoft.EntityFrameworkCore;
using Pitlane.Application.Attachments;
using Pitlane.Application.Cars;
using Pitlane.Application.Persistence;

namespace Pitlane.Application.Entries;

/// <summary>Reads a car's entries as a <see cref="Timeline"/>: reverse-chronological, grouped by year and month, with totals.</summary>
public sealed class TimelineService(IDbContextFactory<PitlaneDbContext> dbFactory)
{
    public Task<Timeline> GetAsync(int carId, CancellationToken cancellationToken = default) =>
        GetAsync(carId, category: null, cancellationToken);

    /// <summary>
    /// The timeline narrowed to one <paramref name="category"/>; <c>null</c> shows all categories. Totals cover the
    /// shown entries only; thread info ("follow-up of …", thread summaries, the trace) comes from all the car's entries.
    /// </summary>
    public async Task<Timeline> GetAsync(int carId, EntryCategory? category, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entries = await db.Set<Entry>().AsNoTracking().Where(e => e.CarId == carId).ToListAsync(cancellationToken);
        var fuelType = await db.Set<Car>().Where(c => c.Id == carId).Select(c => c.FuelType).FirstOrDefaultAsync(cancellationToken);
        var quantityUnit = fuelType.QuantityUnit();
        var attachmentCounts = await db.Set<Attachment>()
            .Where(a => a.Entry!.CarId == carId)
            .GroupBy(a => a.EntryId)
            .Select(g => new { EntryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.EntryId, g => g.Count, cancellationToken);

        // Sorting and summing happen in memory: SQLite stores decimals as text and can't order or sum them.
        var rows = entries
            .Where(e => category is null || e.Category == category)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .Select(e => new TimelineRow(e) { QuantityUnit = quantityUnit, AttachmentCount = attachmentCounts.GetValueOrDefault(e.Id) })
            .ToList();

        return Build(WithThreads(rows, entries));
    }

    /// <summary>Adds the follow-up display data: "follow-up of …", root summaries and the thread trace.</summary>
    private static List<TimelineRow> WithThreads(List<TimelineRow> rows, List<Entry> entries)
    {
        var titles = entries.ToDictionary(e => e.Id, e => e.DisplayTitle);
        var index = rows.Select((r, i) => (r.Entry.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var threads = EntryThreads.All(entries);

        var summaries = threads.ToDictionary(t => t.Root.Entry.Id, t => new ThreadSummary(t.Root.Entry.Id, t.Count, t.Total));
        var members = threads.SelectMany(t => t.Nodes).Select(n => n.Entry.Id).ToHashSet();
        var spans = threads
            .Select(t => t.Nodes.Where(n => index.ContainsKey(n.Entry.Id)).Select(n => index[n.Entry.Id]).ToList())
            .Where(i => i.Count > 0)
            .Select(i => (Top: i.Min(), Bottom: i.Max()))
            .ToList();

        return rows.Select((row, i) => row with
        {
            FollowsTitle = row.Entry.FollowsEntryId is { } followed ? titles.GetValueOrDefault(followed) : null,
            ThreadSummary = summaries.GetValueOrDefault(row.Entry.Id),
            Trace = new ThreadTrace(
                IsMember: members.Contains(row.Entry.Id),
                LineAbove: spans.Any(s => s.Top < i && i <= s.Bottom),
                LineBelow: spans.Any(s => s.Top <= i && i < s.Bottom)),
        }).ToList();
    }

    private static Timeline Build(IReadOnlyList<TimelineRow> rows)
    {
        var years = rows
            .GroupBy(r => r.Entry.Date.Year)
            .Select(year =>
            {
                var months = year
                    .GroupBy(r => r.Entry.Date.Month)
                    .Select(month => new TimelineMonth(year.Key, month.Key, month.Sum(r => r.Entry.Amount), month.ToList()))
                    .ToList();
                return new TimelineYear(year.Key, months.Sum(m => m.Total), months);
            })
            .ToList();

        return new Timeline(years);
    }
}
