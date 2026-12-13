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
}
