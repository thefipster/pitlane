using Pitlane.Application.Entries;

namespace Pitlane.Tests.Entries;

public sealed class EntryDuplicateTests
{
    private static readonly DateOnly Today = new(2026, 12, 13);

    private static Entry Insurance() => new()
    {
        Id = 42,
        CarId = 7,
        Date = new DateOnly(2025, 12, 1),
        Category = EntryCategory.Insurance,
        Title = "Annual insurance",
        Amount = 612.40m,
        Odometer = 48_200,
        Notes = "Comprehensive, 300 EUR excess",
    };

    [Fact]
    public void A_duplicate_copies_every_field_except_the_date()
    {
        var duplicate = EntryInput.DuplicateOf(Insurance(), Today);

        Assert.Equal(EntryCategory.Insurance, duplicate.Category);
        Assert.Equal("Annual insurance", duplicate.Title);
        Assert.Equal(612.40m, duplicate.Amount);
        Assert.Equal(48_200, duplicate.Odometer);
        Assert.Equal("Comprehensive, 300 EUR excess", duplicate.Notes);
    }

    [Fact]
    public void A_duplicate_is_dated_today()
    {
        var duplicate = EntryInput.DuplicateOf(Insurance(), Today);

        Assert.Equal(Today, duplicate.Date);
    }
}
