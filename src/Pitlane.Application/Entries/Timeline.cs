namespace Pitlane.Application.Entries;

/// <summary>A car's entries for the timeline: newest first, grouped by year and month (DESIGN.md "Timeline").</summary>
public sealed record Timeline(IReadOnlyList<TimelineYear> Years)
{
    /// <summary>All rows, newest first.</summary>
    public IEnumerable<TimelineRow> Entries => Years.SelectMany(y => y.Months).SelectMany(m => m.Rows);
}

/// <summary>One year of the timeline, shown as the watermark year. Months are newest first.</summary>
public sealed record TimelineYear(int Year, decimal Total, IReadOnlyList<TimelineMonth> Months);

/// <summary>One month of the timeline: heading plus month total (credits reduce it). Rows are newest first.</summary>
public sealed record TimelineMonth(int Year, int Month, decimal Total, IReadOnlyList<TimelineRow> Rows);

/// <summary>
/// One entry on the timeline. Holds the stored <see cref="Entries.Entry"/> plus anything the row shows that
/// is not an entry field (add such display data here and fill it in <see cref="TimelineService"/>).
/// </summary>
public sealed record TimelineRow(Entry Entry)
{
    /// <summary>Negative amounts are credits: shown in green, they reduce totals.</summary>
    public bool IsCredit => Entry.Amount < 0;

    /// <summary>The car's unit for <see cref="Entries.Entry.Quantity"/>: litres or kWh.</summary>
    public QuantityUnit QuantityUnit { get; init; }
    /// <summary>Display title of the entry this one follows up on ("follow-up of …"), if any; its category name when untitled.</summary>
    public string? FollowsTitle { get; init; }

    /// <summary>Set on the root row of a thread of two or more entries: "Thread of N entries, … in total".</summary>
    public ThreadSummary? ThreadSummary { get; init; }

    /// <summary>How the violet thread trace passes this row in the right gutter.</summary>
    public ThreadTrace Trace { get; init; } = ThreadTrace.None;

    /// <summary>How many files are attached; shown next to the title.</summary>
    public int AttachmentCount { get; init; }
}

/// <summary>A thread's size and total cost (credits included), shown on its root row. Opens the thread view.</summary>
public sealed record ThreadSummary(int RootEntryId, int Count, decimal Total);

/// <summary>
/// The thread trace at one timeline row: a dot if the row is in a thread, and the line joining the rows of a
/// thread running up and/or down from it (also through unrelated rows lying between thread members).
/// </summary>
public sealed record ThreadTrace(bool IsMember, bool LineAbove, bool LineBelow)
{
    public static readonly ThreadTrace None = new(false, false, false);
}
