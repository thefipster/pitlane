using Pitlane.Application.Cars;

namespace Pitlane.Application.Entries;

/// <summary>What the quantity of a Fuel / Charging entry is measured in (SPEC §2.1).</summary>
public enum QuantityUnit
{
    Litres,
    Kilowatthours,
}

public static class QuantityUnitExtensions
{
    /// <summary>Electric cars log kWh; everything else, including Hybrid and an unset fuel type, logs litres.</summary>
    public static QuantityUnit QuantityUnit(this FuelType? fuelType) =>
        fuelType == FuelType.Electric ? Entries.QuantityUnit.Kilowatthours : Entries.QuantityUnit.Litres;

    /// <summary>The short unit shown beside numbers, e.g. <c>L</c> or <c>kWh</c>.</summary>
    public static string Symbol(this QuantityUnit unit) => unit switch
    {
        Entries.QuantityUnit.Kilowatthours => "kWh",
        _ => "L",
    };

    /// <summary>The unit in "per …" phrases, e.g. <c>1,80 € per litre</c>.</summary>
    public static string PerName(this QuantityUnit unit) => unit switch
    {
        Entries.QuantityUnit.Kilowatthours => "kWh",
        _ => "litre",
    };
}
