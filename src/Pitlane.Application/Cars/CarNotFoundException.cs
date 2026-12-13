namespace Pitlane.Application.Cars;

/// <summary>Thrown when a car id does not exist (e.g. it was deleted in another tab).</summary>
public sealed class CarNotFoundException(int id) : Exception($"There is no car with id {id}.")
{
    public int CarId { get; } = id;
}
