namespace Pitlane.Application.Entries;

/// <summary>
/// A car's cost figures for the home rows and the car header. Credits (negative amounts) reduce the totals.
/// </summary>
/// <param name="Year">The calendar year <see cref="CostInYear"/> covers.</param>
/// <param name="LatestOdometer">Odometer of the newest entry that logged one, or <c>null</c>.</param>
public sealed record CarTotals(int CarId, int Year, decimal CostInYear, decimal TotalCost, int? LatestOdometer);
