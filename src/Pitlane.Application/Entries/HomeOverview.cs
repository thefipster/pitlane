using Pitlane.Application.Formatting;

namespace Pitlane.Application.Entries;

/// <summary>
/// The at-a-glance figures for the home page: this year's spend across non-archived cars and,
/// per car, a 12-month strip of this year's spend (index 0 = January). Credits reduce a month.
/// </summary>
/// <param name="CurrentMonth">1–12; the strip highlights this month.</param>
/// <param name="ActiveCarCount">Non-archived cars.</param>
/// <param name="LargestMonth">Largest single month across non-archived cars; the shared bar scale.</param>
public sealed record HomeOverview(
    int Year,
    int CurrentMonth,
    decimal SpentThisYear,
    int ActiveCarCount,
    decimal LargestMonth,
    IReadOnlyDictionary<int, IReadOnlyList<decimal>> MonthlySpend)
{
    private const double MinimumBarPercent = 3;

    private static readonly string[] SmallNumbers =
        ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve"];

    /// <summary>The sentence under "All cars", or <c>null</c> when no car is active.</summary>
    public string? Summary(PitlaneFormatter format)
    {
        if (ActiveCarCount == 0)
        {
            return null;
        }

        if (SpentThisYear == 0)
        {
            return $"Nothing spent in {Year} yet.";
        }

        var count = ActiveCarCount < SmallNumbers.Length ? SmallNumbers[ActiveCarCount] : ActiveCarCount.ToString(format.Culture);
        var cars = ActiveCarCount == 1 ? "on one car" : $"across {count} cars";
        return $"{format.Money(SpentThisYear)} spent in {Year} {cars}.";
    }

    /// <summary>Bar height in percent of the strip; empty and credit months keep a small visible stub.</summary>
    public static double BarHeightPercent(decimal value, decimal max)
    {
        if (max <= 0 || value <= 0)
        {
            return MinimumBarPercent;
        }

        return Math.Max(MinimumBarPercent, Math.Round((double)(value / max * 100), 1));
    }
}
