using Pitlane.Application.Formatting;

namespace Pitlane.Application.Cars;

/// <summary>Short descriptions of a car for the home rows and the car header.</summary>
public static class CarDescription
{
    /// <summary>The facts that are set, in display order: "Make Model", year, plate.</summary>
    public static IReadOnlyList<string> Facts(Car car)
    {
        var facts = new List<string>();
        var makeModel = string.Join(' ', new[] { car.Make, car.Model }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (makeModel.Length > 0)
        {
            facts.Add(makeModel);
        }

        if (car.Year is { } year)
        {
            facts.Add(year.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(car.LicensePlate))
        {
            facts.Add(car.LicensePlate);
        }

        return facts;
    }

    /// <summary>Shown for an archived car instead of its spend strip, e.g. "Sold 14.03.2025 for 3.200 €".</summary>
    public static string ArchivedNote(Car car, PitlaneFormatter format) => (car.SaleDate, car.SalePrice) switch
    {
        ({ } date, { } price) => $"Sold {format.Date(date)} for {format.Money(price, 0)}",
        ({ } date, null) => $"Sold {format.Date(date)}",
        (null, { } price) => $"Sold for {format.Money(price, 0)}",
        _ => "Archived",
    };
}
