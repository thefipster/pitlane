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
}
