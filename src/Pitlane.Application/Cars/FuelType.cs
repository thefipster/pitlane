namespace Pitlane.Application.Cars;

/// <summary>What a car runs on (SPEC §2.1). Electric cars log fuel in kWh, everything else in litres.</summary>
public enum FuelType
{
    Petrol,
    Diesel,
    Electric,
    Hybrid,
    Other,
}
