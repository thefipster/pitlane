namespace Pitlane.Application.Entries;

/// <summary>
/// What the entry form knows about the car's other entries, so it can check the input as it is typed
/// without going back to the database: the quantity unit, the last odometer and the odometer warning
/// (SPEC §2.2 rules), and the fuel price compared with the previous fill.
/// </summary>
public sealed class EntryFormContext
{
    private readonly int? _editingEntryId;
    private readonly IReadOnlyList<Entry> _others;

    /// <param name="editingEntryId">The entry being edited, or <c>null</c> for a new entry.</param>
    /// <param name="others">The car's entries, without the one being edited.</param>
    internal EntryFormContext(QuantityUnit unit, int? editingEntryId, IReadOnlyList<Entry> others)
    {
        Unit = unit;
        _editingEntryId = editingEntryId;
        _others = others;
        LastOdometer = others
            .Where(e => e.Odometer is not null)
            .OrderByDescending(e => e.Date)
            .ThenByDescending(e => e.Id)
            .Select(e => e.Odometer)
            .FirstOrDefault();
    }

    /// <summary>Litres or kWh, from the car's fuel type.</summary>
    public QuantityUnit Unit { get; }

    /// <summary>The odometer of the newest entry that logged one: the pre-fill for a new entry.</summary>
    public int? LastOdometer { get; }

    /// <summary>
    /// Warns when the odometer is lower than that of a chronologically earlier entry of the car. Names the
    /// highest such odometer. Saving is still allowed; this is only a hint at a typo.
    /// </summary>
    public OdometerWarning? CheckOdometer(DateOnly? date, int? odometer)
    {
        if (date is not { } day || odometer is not { } km)
        {
            return null;
        }

        return EarlierThan(day)
            .Where(e => e.Odometer > km)
            .OrderByDescending(e => e.Odometer)
            .ThenByDescending(e => e.Date)
            .Select(e => new OdometerWarning(e.Odometer!.Value, e.Date))
            .FirstOrDefault();
    }

    /// <summary>
    /// The price per litre (or kWh) of a fill, compared with the previous Fuel / Charging entry that logged a
    /// quantity. Prices are rounded to cents, so the difference matches what is shown. <c>null</c> without a
    /// positive amount and quantity.
    /// </summary>
    public FuelPriceCheck? CheckFuelPrice(DateOnly? date, decimal? amount, decimal? quantity)
    {
        if (amount is not > 0 || quantity is not > 0)
        {
            return null;
        }

        var previous = date is { } day
            ? EarlierThan(day)
                .Where(e => e.Category == EntryCategory.FuelCharging && e.Quantity > 0 && e.Amount > 0)
                .OrderByDescending(e => e.Date)
                .ThenByDescending(e => e.Id)
                .FirstOrDefault()
            : null;

        return new FuelPriceCheck(
            PricePer(amount.Value, quantity.Value),
            previous is null ? null : PricePer(previous.Amount, previous.Quantity!.Value));
    }

    private static decimal PricePer(decimal amount, decimal quantity) =>
        Math.Round(amount / quantity, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Entries before <paramref name="date"/>. On the same day, every other entry counts as earlier for a new
    /// entry; when editing, only those added before the edited one (lower id).
    /// </summary>
    private IEnumerable<Entry> EarlierThan(DateOnly date) =>
        _others.Where(e => e.Date < date || (e.Date == date && (_editingEntryId is null || e.Id < _editingEntryId)));
}

/// <summary>The odometer is lower than the <paramref name="EarlierOdometer"/> logged on <paramref name="EarlierDate"/>.</summary>
public sealed record OdometerWarning(int EarlierOdometer, DateOnly EarlierDate);

/// <summary>A fill's price per unit, and the previous fill's if there was one.</summary>
public sealed record FuelPriceCheck(decimal PricePerUnit, decimal? PreviousPricePerUnit)
{
    /// <summary>Positive when this fill is dearer than the previous one; <c>null</c> without a previous fill.</summary>
    public decimal? Difference => PricePerUnit - PreviousPricePerUnit;
}
