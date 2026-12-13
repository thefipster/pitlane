namespace Pitlane.Application.Cars;

/// <summary>A car whose costs are tracked (SPEC §2.1). The purchase price is not a field: it is recorded as a Purchase entry.</summary>
public class Car
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    public int? Year { get; set; }

    public string? LicensePlate { get; set; }

    public string? Vin { get; set; }

    public FuelType? FuelType { get; set; }

    public string? Notes { get; set; }

    public DateOnly? SaleDate { get; set; }

    public decimal? SalePrice { get; set; }

    /// <summary>Archived cars are hidden from the default car list and the side rail; their data stays intact.</summary>
    public bool IsArchived { get; set; }
}
