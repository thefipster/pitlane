using Pitlane.Application.Cars;
using Pitlane.Application.Formatting;

namespace Pitlane.Tests.Cars;

public class CarDescriptionTests
{
    private static readonly PitlaneFormatter German = PitlaneFormatter.Create(currency: "EUR", culture: "de-DE");

    [Fact]
    public void Facts_list_make_and_model_then_year_then_plate()
    {
        var car = new Car { Name = "Golf", Make = "Volkswagen", Model = "Golf VII", Year = 2017, LicensePlate = "B-GO 1234" };

        Assert.Equal(["Volkswagen Golf VII", "2017", "B-GO 1234"], CarDescription.Facts(car));
    }

    [Fact]
    public void Facts_skip_missing_fields()
    {
        Assert.Equal(["Renault", "E-ZO 77"], CarDescription.Facts(new Car { Name = "Zoe", Make = "Renault", LicensePlate = "E-ZO 77" }));
        Assert.Empty(CarDescription.Facts(new Car { Name = "Zoe" }));
    }

    [Theory]
    [InlineData("2025-03-14", "3200", "Sold 14.03.2025 for 3.200 €")]
    [InlineData("2025-03-14", null, "Sold 14.03.2025")]
    [InlineData(null, "3200", "Sold for 3.200 €")]
    [InlineData(null, null, "Archived")]
    public void Archived_note_describes_the_sale(string? saleDate, string? salePrice, string expected)
    {
        var car = new Car
        {
            Name = "Fiesta",
            IsArchived = true,
            SaleDate = saleDate is null ? null : DateOnly.Parse(saleDate, System.Globalization.CultureInfo.InvariantCulture),
            SalePrice = salePrice is null ? null : decimal.Parse(salePrice, System.Globalization.CultureInfo.InvariantCulture),
        };

        Assert.Equal(expected, CarDescription.ArchivedNote(car, German));
    }
}
