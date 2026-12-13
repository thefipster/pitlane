using System.Globalization;

namespace Pitlane.Application.Formatting;

/// <summary>
/// Formats money, numbers, dates and distances for display, using the configured
/// currency (<c>PITLANE_CURRENCY</c>) and culture (<c>PITLANE_CULTURE</c>).
/// </summary>
public sealed class PitlaneFormatter
{
    private readonly NumberFormatInfo _numbers;
    private readonly DateTimeFormatInfo _dates;

    private PitlaneFormatter(CultureInfo culture)
    {
        Culture = culture;
        _numbers = culture.NumberFormat;
        _dates = culture.DateTimeFormat;
    }

    /// <summary>
    /// The configured culture with the configured currency symbol and English month and day names
    /// (the UI language is English). Use it as the app culture so widgets such as date pickers and
    /// numeric fields parse and display the same way as this formatter.
    /// </summary>
    public CultureInfo Culture { get; }

    public const string DefaultCurrency = "EUR";
    public const string DefaultCulture = "de-DE";

    /// <summary>
    /// Creates a formatter for an ISO 4217 currency code and a culture name.
    /// Blank values fall back to <see cref="DefaultCurrency"/> and <see cref="DefaultCulture"/>.
    /// </summary>
    public static PitlaneFormatter Create(string? currency, string? culture)
    {
        var currencyCode = string.IsNullOrWhiteSpace(currency) ? DefaultCurrency : currency.Trim();
        var baseCulture = CultureInfo.GetCultureInfo(string.IsNullOrWhiteSpace(culture) ? DefaultCulture : culture.Trim());

        var configured = new CultureInfo(baseCulture.Name, useUserOverride: false);
        configured.NumberFormat.CurrencySymbol = CurrencySymbolFor(currencyCode, baseCulture);

        var english = CultureInfo.InvariantCulture.DateTimeFormat;
        var dates = configured.DateTimeFormat;
        dates.MonthNames = english.MonthNames;
        dates.MonthGenitiveNames = english.MonthNames;
        dates.AbbreviatedMonthNames = english.AbbreviatedMonthNames;
        dates.AbbreviatedMonthGenitiveNames = english.AbbreviatedMonthNames;
        dates.DayNames = english.DayNames;
        dates.AbbreviatedDayNames = english.AbbreviatedDayNames;
        dates.ShortestDayNames = english.ShortestDayNames;

        return new PitlaneFormatter(CultureInfo.ReadOnly(configured));
    }

    /// <summary>
    /// Finds the symbol for an ISO 4217 code: the culture's own symbol if its region uses that currency,
    /// otherwise the symbol of any region that does, otherwise the code itself.
    /// </summary>
    private static string CurrencySymbolFor(string isoCode, CultureInfo culture)
    {
        if (!culture.IsNeutralCulture && culture.Name.Length > 0
            && new RegionInfo(culture.Name).ISOCurrencySymbol.Equals(isoCode, StringComparison.OrdinalIgnoreCase))
        {
            return culture.NumberFormat.CurrencySymbol;
        }

        foreach (var specific in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            var region = new RegionInfo(specific.Name);
            if (region.ISOCurrencySymbol.Equals(isoCode, StringComparison.OrdinalIgnoreCase))
            {
                return region.CurrencySymbol;
            }
        }

        return isoCode.ToUpperInvariant();
    }

    /// <summary>The symbol of the configured currency, e.g. <c>€</c>, for unit labels beside amount fields.</summary>
    public string CurrencySymbol => _numbers.CurrencySymbol;

    /// <summary>Formats an amount with the currency symbol, e.g. <c>1.234,56 €</c> (or <c>9.500 €</c> with no decimals).</summary>
    public string Money(decimal amount, int decimals = 2) => amount.ToString("C" + decimals, _numbers);

    /// <summary>Formats a date as the culture's short date, e.g. <c>13.12.2026</c>.</summary>
    public string Date(DateOnly date) => date.ToString("d", _dates);

    /// <summary>Formats a number with thousands separators and a fixed number of decimals, e.g. <c>41,46</c>.</summary>
    public string Number(decimal value, int decimals = 0) => value.ToString("N" + decimals, _numbers);

    /// <summary>Formats a distance in kilometres, e.g. <c>87.412 km</c>.</summary>
    public string Km(int kilometres) => kilometres.ToString("N0", _numbers) + " km";

    /// <summary>English month name for a month number (1–12), e.g. <c>December</c>. The UI language is English.</summary>
    public string MonthName(int month) => _dates.GetMonthName(month);

    /// <summary>English abbreviated month name for a month number (1–12), e.g. <c>Dec</c>.</summary>
    public string MonthShortName(int month) => _dates.GetAbbreviatedMonthName(month);
}
