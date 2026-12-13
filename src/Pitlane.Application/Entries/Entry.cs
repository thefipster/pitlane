using Pitlane.Application.Cars;

namespace Pitlane.Application.Entries;

/// <summary>One cost on a car (SPEC §2.2). Negative amounts are credits (refunds, payouts) and reduce totals.</summary>
public class Entry
{
    public int Id { get; set; }

    public int CarId { get; set; }

    public Car? Car { get; set; }

    /// <summary>Date only, no time of day.</summary>
    public DateOnly Date { get; set; }

    public EntryCategory Category { get; set; }

    public required string Title { get; set; }

    /// <summary><c>0</c> and negative amounts are allowed.</summary>
    public decimal Amount { get; set; }

    /// <summary>Odometer reading in km, if logged.</summary>
    public int? Odometer { get; set; }

    public string? Notes { get; set; }

    /// <summary>Litres or kWh (see <see cref="QuantityUnit"/>). Fuel / Charging only; <c>null</c> for other categories.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Whether the tank (or battery) was filled up. Fuel / Charging only; <c>null</c> for other categories.</summary>
    public bool? IsFullTank { get; set; }
    /// <summary>The earlier entry of the same car this one follows up on (SPEC §2.3), if any.</summary>
    public int? FollowsEntryId { get; set; }

    /// <summary>When the next inspection is due. Only set on <see cref="EntryCategory.Inspection"/> entries.</summary>
    public DateOnly? NextDueDate { get; set; }
}
