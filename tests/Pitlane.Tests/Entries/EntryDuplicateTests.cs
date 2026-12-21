using Pitlane.Application.Entries;

namespace Pitlane.Tests.Entries;

public sealed class EntryDuplicateTests
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private static Entry Inspection() => new()
    {
        Id = 42,
        CarId = 7,
        Date = new DateOnly(2025, 12, 1),
        Category = EntryCategory.Inspection,
        Title = "Main inspection",
        Amount = 612.40m,
        Odometer = 48_200,
        Notes = "Passed without defects",
        NextDueDate = new DateOnly(2027, 12, 1),
    };

    [Fact]
    public void A_duplicate_copies_every_field_except_the_date()
    {
        var duplicate = EntryInput.DuplicateOf(Inspection(), Today);

        Assert.Equal(EntryCategory.Inspection, duplicate.Category);
        Assert.Equal("Main inspection", duplicate.Title);
        Assert.Equal(612.40m, duplicate.Amount);
        Assert.Equal(48_200, duplicate.Odometer);
        Assert.Equal("Passed without defects", duplicate.Notes);
        Assert.Equal(new DateOnly(2027, 12, 1), duplicate.NextDueDate);
    }

    [Fact]
    public void A_duplicate_is_dated_today()
    {
        var duplicate = EntryInput.DuplicateOf(Inspection(), Today);

        Assert.Equal(Today, duplicate.Date);
    }

    [Fact]
    public void A_duplicate_does_not_copy_the_follow_up_link()
    {
        var repair = new Entry
        {
            Id = 43,
            CarId = 7,
            Date = new DateOnly(2025, 12, 8),
            Category = EntryCategory.Repair,
            Title = "Brake discs",
            Amount = 412.80m,
            FollowsEntryId = 42,
        };

        var duplicate = EntryInput.DuplicateOf(repair, Today);

        Assert.Null(duplicate.FollowsEntryId);
    }

    [Fact]
    public void A_duplicate_of_an_untitled_entry_is_untitled()
    {
        var tax = new Entry { Id = 44, CarId = 7, Date = new DateOnly(2025, 4, 1), Category = EntryCategory.Tax, Amount = 140m };

        var duplicate = EntryInput.DuplicateOf(tax, Today);

        Assert.Null(duplicate.Title);
    }
}
