using System.ComponentModel.DataAnnotations;

namespace Pitlane.Application.Cars;

/// <summary>The editable fields of a car, as filled in by the create and edit form.</summary>
public sealed class CarInput
{
    public const int NameMaxLength = 100;
    public const int TextMaxLength = 100;

    [Required(AllowEmptyStrings = false, ErrorMessage = "Give the car a name.")]
    [StringLength(NameMaxLength)]
    public string? Name { get; set; }

    [StringLength(TextMaxLength)]
    public string? Make { get; set; }

    [StringLength(TextMaxLength)]
    public string? Model { get; set; }

    [Range(1886, 2200, ErrorMessage = "Enter a year like 2017.")]
    public int? Year { get; set; }

    [StringLength(TextMaxLength)]
    public string? LicensePlate { get; set; }

    [StringLength(TextMaxLength)]
    public string? Vin { get; set; }

    public FuelType? FuelType { get; set; }

    public string? Notes { get; set; }

    public DateOnly? SaleDate { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "The sale price can't be negative.")]
    public decimal? SalePrice { get; set; }

    /// <summary>Pre-fills the form with a stored car.</summary>
    public static CarInput From(Car car) => new()
    {
        Name = car.Name,
        Make = car.Make,
        Model = car.Model,
        Year = car.Year,
        LicensePlate = car.LicensePlate,
        Vin = car.Vin,
        FuelType = car.FuelType,
        Notes = car.Notes,
        SaleDate = car.SaleDate,
        SalePrice = car.SalePrice,
    };
}
