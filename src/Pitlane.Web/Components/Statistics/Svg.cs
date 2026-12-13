using System.Globalization;

namespace Pitlane.Web.Components.Statistics;

/// <summary>Writes SVG coordinates culture-independently (the UI culture may use a decimal comma).</summary>
public static class Svg
{
    public static string N(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    public static string N(decimal value) => N((double)value);
}
