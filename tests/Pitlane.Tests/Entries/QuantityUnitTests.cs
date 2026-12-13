using Pitlane.Application.Cars;
using Pitlane.Application.Entries;

namespace Pitlane.Tests.Entries;

public sealed class QuantityUnitTests
{
    [Theory]
    [InlineData(FuelType.Electric, QuantityUnit.Kilowatthours)]
    [InlineData(FuelType.Petrol, QuantityUnit.Litres)]
    [InlineData(FuelType.Diesel, QuantityUnit.Litres)]
    [InlineData(FuelType.Hybrid, QuantityUnit.Litres)]
    [InlineData(FuelType.Other, QuantityUnit.Litres)]
    public void The_quantity_unit_follows_the_fuel_type(FuelType fuelType, QuantityUnit expected)
    {
        Assert.Equal(expected, ((FuelType?)fuelType).QuantityUnit());
    }

    [Fact]
    public void A_car_without_a_fuel_type_logs_litres()
    {
        Assert.Equal(QuantityUnit.Litres, ((FuelType?)null).QuantityUnit());
    }

    [Theory]
    [InlineData(QuantityUnit.Litres, "L", "litre")]
    [InlineData(QuantityUnit.Kilowatthours, "kWh", "kWh")]
    public void Units_have_a_symbol_and_a_per_unit_name(QuantityUnit unit, string symbol, string perName)
    {
        Assert.Equal(symbol, unit.Symbol());
        Assert.Equal(perName, unit.PerName());
    }
}
