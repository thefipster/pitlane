using Pitlane.Application.Formatting;

namespace Pitlane.Tests.Formatting;

public class PitlaneFormatterTests
{
    private static readonly PitlaneFormatter German = PitlaneFormatter.Create(currency: "EUR", culture: "de-DE");

    [Fact]
    public void Money_uses_culture_separators_and_currency_symbol()
    {
        Assert.Equal("1.234,56 €", German.Money(1234.56m));
    }

    [Theory]
    [InlineData("USD", "en-US", "$1,234.56")]
    [InlineData("EUR", "en-US", "€1,234.56")]
    [InlineData("GBP", "de-DE", "1.234,56 £")]
    public void Money_uses_the_symbol_of_the_configured_currency_in_the_configured_culture(string currency, string culture, string expected)
    {
        Assert.Equal(expected, PitlaneFormatter.Create(currency, culture).Money(1234.56m));
    }

    [Fact]
    public void Money_falls_back_to_the_currency_code_when_no_symbol_is_known()
    {
        Assert.Equal("1.234,56 XYZ", PitlaneFormatter.Create("XYZ", "de-DE").Money(1234.56m));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", " ")]
    public void Unset_settings_default_to_euro_and_german_formatting(string? currency, string? culture)
    {
        var formatter = PitlaneFormatter.Create(currency, culture);

        Assert.Equal("1.234,56 €", formatter.Money(1234.56m));
    }

    [Theory]
    [InlineData("de-DE", "13.12.2026")]
    [InlineData("en-US", "12/13/2026")]
    public void Date_uses_the_short_date_of_the_configured_culture(string culture, string expected)
    {
        Assert.Equal(expected, PitlaneFormatter.Create("EUR", culture).Date(new DateOnly(2026, 12, 13)));
    }

    [Theory]
    [InlineData(41.46, 2, "41,46")]
    [InlineData(1.8, 2, "1,80")]
    [InlineData(87412, 0, "87.412")]
    [InlineData(6.449, 1, "6,4")]
    public void Number_uses_culture_separators_and_a_fixed_number_of_decimals(double value, int decimals, string expected)
    {
        Assert.Equal(expected, German.Number((decimal)value, decimals));
    }

    [Fact]
    public void Km_formats_a_distance_with_thousands_separator_and_unit()
    {
        Assert.Equal("87.412 km", German.Km(87412));
        Assert.Equal("87,412 km", PitlaneFormatter.Create("USD", "en-US").Km(87412));
    }

    [Fact]
    public void Month_names_stay_english_whatever_the_culture()
    {
        Assert.Equal("December", German.MonthName(12));
        Assert.Equal("Mar", German.MonthShortName(3));
        Assert.Equal("May", PitlaneFormatter.Create("EUR", "fr-FR").MonthName(5));
    }

    [Fact]
    public void Money_can_round_to_whole_units()
    {
        Assert.Equal("9.500 €", German.Money(9499.6m, decimals: 0));
    }

    [Fact]
    public void Negative_money_keeps_the_minus_sign()
    {
        Assert.Equal("-45,58 €", German.Money(-45.58m));
    }

    [Fact]
    public void Currency_symbol_is_exposed_for_unit_labels()
    {
        Assert.Equal("€", German.CurrencySymbol);
    }

    [Fact]
    public void Culture_for_widgets_keeps_culture_formats_but_english_month_and_day_names()
    {
        var culture = German.Culture;

        Assert.Equal("13.12.2026", new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Unspecified).ToString("d", culture));
        Assert.Equal("1.234,56", 1234.56m.ToString("N2", culture));
        Assert.Equal("1.234,56 €", 1234.56m.ToString("C", culture));
        Assert.Equal("Sunday, December 13", new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Unspecified).ToString("dddd, MMMM d", culture));
        Assert.Equal("Sun Dec", new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Unspecified).ToString("ddd MMM", culture));
    }
}
