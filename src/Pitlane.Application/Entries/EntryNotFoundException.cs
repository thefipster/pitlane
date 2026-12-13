namespace Pitlane.Application.Entries;

/// <summary>Thrown when an entry id does not exist (e.g. it was deleted in another tab).</summary>
public sealed class EntryNotFoundException(int id) : Exception($"There is no entry with id {id}.")
{
    public int EntryId { get; } = id;
}
