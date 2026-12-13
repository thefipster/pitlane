namespace Pitlane.Application.Entries;

/// <summary>The data behind the charts on a car's Statistics tab (DESIGN.md "Statistics").</summary>
public sealed record CarCharts(
    QuantityUnit Unit,
    Statistic<YearDisc> YearDisc,
    Statistic<CategoryCosts> RunningCostsByCategory,
    Statistic<YearCosts> CostPerYear,
    Statistic<FuelPriceTrend> FuelPriceTrend);

/// <summary>Spend per month of one year, drawn as a disc of 12 sectors.</summary>
/// <param name="Months">Twelve month totals, January first. Credits can make a month negative.</param>
/// <param name="CurrentMonth">Today's month (1–12) when <paramref name="Year"/> is the current year, else <c>null</c>.</param>
/// <param name="HighestMonth">The month (1–12) with the highest spend above zero, or <c>null</c> if none.</param>
public sealed record YearDisc(int Year, decimal Total, IReadOnlyList<decimal> Months, int? CurrentMonth, int? HighestMonth)
{
    /// <summary>The largest month total, at least zero; sector radii scale against it.</summary>
    public decimal Max => Months.Count == 0 ? 0m : Math.Max(0m, Months.Max());
}

/// <summary>Spend per category without Purchase entries, highest first.</summary>
/// <param name="Purchase">Sum of the Purchase entries left out, or <c>null</c> if there are none.</param>
public sealed record CategoryCosts(IReadOnlyList<CategoryCost> Categories, decimal? Purchase)
{
    /// <summary>The largest absolute amount; bar lengths scale against it.</summary>
    public decimal Max => Categories.Count == 0 ? 0m : Categories.Max(c => Math.Abs(c.Amount));
}

public sealed record CategoryCost(EntryCategory Category, decimal Amount);

/// <summary>Spend per calendar year, every year from the first entry to the last shown (gaps as zero).</summary>
/// <param name="CurrentYear">Today's year; drawn highlighted when it is in <paramref name="Years"/>.</param>
/// <param name="Scale">The top of the value axis. A purchase year far above the rest is drawn broken above it.</param>
/// <param name="Ticks">Gridline values from 0 up to <paramref name="Scale"/>.</param>
public sealed record YearCosts(IReadOnlyList<YearCost> Years, int CurrentYear, decimal Scale, IReadOnlyList<decimal> Ticks)
{
    /// <summary>Whether a bar exceeds the axis and is drawn broken.</summary>
    public bool IsBroken(YearCost year) => year.Amount > Scale;
}

/// <param name="IncludesPurchase">Whether the year contains a Purchase entry.</param>
public sealed record YearCost(int Year, decimal Amount, bool IncludesPurchase);

/// <summary>Price per litre or kWh (amount ÷ quantity) of each fill over time, oldest first.</summary>
/// <param name="Low">Bottom of the value axis.</param>
/// <param name="High">Top of the value axis.</param>
/// <param name="Ticks">Gridline values between <paramref name="Low"/> and <paramref name="High"/>.</param>
public sealed record FuelPriceTrend(IReadOnlyList<FuelPricePoint> Points, decimal Low, decimal High, IReadOnlyList<decimal> Ticks)
{
    public FuelPricePoint Lowest => Points.MinBy(p => p.PerUnit)!;

    public FuelPricePoint Highest => Points.MaxBy(p => p.PerUnit)!;
}

public sealed record FuelPricePoint(DateOnly Date, decimal PerUnit);
