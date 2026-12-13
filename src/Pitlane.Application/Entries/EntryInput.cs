using System.ComponentModel.DataAnnotations;

namespace Pitlane.Application.Entries;

/// <summary>The editable fields of an entry, as filled in by the entry form.</summary>
public sealed class EntryInput
{
    public const int TitleMaxLength = 200;

    [Required(ErrorMessage = "Pick a date.")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Pick a category.")]
    public EntryCategory? Category { get; set; }

    /// <summary>Optional; empty or whitespace-only is saved as no title.</summary>
    [StringLength(TitleMaxLength)]
    public string? Title { get; set; }

    /// <summary>Required; <c>0</c> and negative amounts (refunds, payouts) are allowed.</summary>
    [Required(ErrorMessage = "Enter an amount. Use 0 for free work and a negative amount for a refund.")]
    public decimal? Amount { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "The odometer can't be negative.")]
    public int? Odometer { get; set; }

    public string? Notes { get; set; }

    /// <summary>Litres or kWh. Only kept for Fuel / Charging entries.</summary>
    [Range(0d, double.MaxValue, ErrorMessage = "The quantity can't be negative.")]
    public decimal? Quantity { get; set; }

    /// <summary>Whether the tank was filled up; on by default. Only kept for Fuel / Charging entries.</summary>
    public bool IsFullTank { get; set; } = true;
    /// <summary>The entry this one follows up on: same car, any date, no cycles (SPEC §2.3).</summary>
    public int? FollowsEntryId { get; set; }

    /// <summary>When the next inspection is due. Only kept for <see cref="EntryCategory.Inspection"/> entries.</summary>
    public DateOnly? NextDueDate { get; set; }

    /// <summary>Pre-fills the form with a stored entry.</summary>
    public static EntryInput From(Entry entry) => new()
    {
        Date = entry.Date,
        Category = entry.Category,
        Title = entry.Title,
        Amount = entry.Amount,
        Odometer = entry.Odometer,
        Notes = entry.Notes,
        Quantity = entry.Quantity,
        IsFullTank = entry.IsFullTank ?? true,
        FollowsEntryId = entry.FollowsEntryId,
        NextDueDate = entry.NextDueDate,
    };

    /// <summary>
    /// Pre-fills a new entry from <paramref name="entry"/> (SPEC "Duplicate entry"): every field is copied
    /// except the date, which becomes <paramref name="today"/>. The follow-up link and attachments are not
    /// copied; clear them here when they become entry fields.
    /// </summary>
    public static EntryInput DuplicateOf(Entry entry, DateOnly today)
    {
        var input = From(entry);
        input.Date = today;
        input.FollowsEntryId = null;
        return input;
    }
}
