namespace Pitlane.Application.Entries;

/// <summary>The key figures of one car (SPEC §3.4), shown on its Statistics tab.</summary>
/// <param name="Unit">What the car's fuel quantities are measured in (L or kWh).</param>
/// <param name="TotalCost">Sum of all entry amounts, credits included.</param>
/// <param name="SalePrice">The car's sale price, if it was sold.</param>
/// <param name="NetCost">Total cost minus the sale price (equal to the total cost while not sold).</param>
/// <param name="FirstEntryDate">Date of the earliest entry, or <c>null</c> without entries.</param>
public sealed record CarStatistics(
    QuantityUnit Unit,
    decimal TotalCost,
    decimal? SalePrice,
    decimal NetCost,
    DateOnly? FirstEntryDate,
    Statistic<RunningCost> RunningCostPerMonth,
    Statistic<CostPerKm> CostPerKm,
    Statistic<Consumption> AverageConsumption,
    Statistic<FuelPrice> LastFuelPrice);

/// <summary>
/// A statistic that either has a <see cref="Value"/> or, when there isn't enough data,
/// a short sentence saying why (<see cref="Unavailable"/>).
/// </summary>
public sealed record Statistic<T>(T? Value, string? Unavailable) where T : class
{
    public static Statistic<T> Of(T value) => new(value, null);

    public static Statistic<T> Missing(string why) => new(null, why);
}

/// <summary>Cost without Purchase entries spread over the months the car has been owned.</summary>
public sealed record RunningCost(decimal PerMonth, int Months);

/// <summary>Net cost per km over the distance between the lowest and highest odometer reading.</summary>
public sealed record CostPerKm(decimal PerKm, int Distance);

/// <summary>Average quantity per 100 km over the stretches between full fills.</summary>
/// <param name="Per100Km">Litres or kWh per 100 km.</param>
/// <param name="Distance">Km covered by the stretches the average is based on.</param>
public sealed record Consumption(decimal Per100Km, int Distance);

/// <summary>Amount ÷ quantity of the latest fill.</summary>
public sealed record FuelPrice(decimal PerUnit, DateOnly Date);
