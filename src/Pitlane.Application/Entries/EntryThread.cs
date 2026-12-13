namespace Pitlane.Application.Entries;

/// <summary>
/// A follow-up thread (SPEC §2.3): the root entry and all its (transitive) follow-ups, with the thread's
/// total cost. Credits reduce the total.
/// </summary>
public sealed record EntryThread(ThreadNode Root)
{
    /// <summary>All entries of the thread, root first, depth first, follow-ups in date order.</summary>
    public IEnumerable<ThreadNode> Nodes => Root.SelfAndDescendants;

    public int Count => Nodes.Count();

    public decimal Total => Nodes.Sum(n => n.Entry.Amount);
}

/// <summary>One entry in a thread with its direct follow-ups, oldest first.</summary>
public sealed record ThreadNode(Entry Entry, IReadOnlyList<ThreadNode> FollowUps, int Depth)
{
    public IEnumerable<ThreadNode> SelfAndDescendants => FollowUps.SelectMany(f => f.SelfAndDescendants).Prepend(this);
}

/// <summary>Builds threads from one car's entries in memory.</summary>
internal static class EntryThreads
{
    /// <summary>Builds the thread containing <paramref name="entryId"/>, or <c>null</c> if it isn't in <paramref name="carEntries"/>.</summary>
    public static EntryThread? Of(int entryId, IReadOnlyCollection<Entry> carEntries)
    {
        var byId = carEntries.ToDictionary(e => e.Id);
        if (!byId.TryGetValue(entryId, out var entry))
        {
            return null;
        }

        return new EntryThread(Node(RootOf(entry, byId), FollowUpsByParent(carEntries), 0));
    }

    /// <summary>Builds every thread with more than one entry.</summary>
    public static IReadOnlyList<EntryThread> All(IReadOnlyCollection<Entry> carEntries)
    {
        var byId = carEntries.ToDictionary(e => e.Id);
        var children = FollowUpsByParent(carEntries);
        return carEntries
            .Where(e => !IsLinked(e, byId) && children.Contains(e.Id))
            .Select(e => new EntryThread(Node(e, children, 0)))
            .ToList();
    }

    /// <summary>The ids of an entry and all its (transitive) follow-ups.</summary>
    public static HashSet<int> SelfAndFollowUps(int entryId, IReadOnlyCollection<Entry> carEntries)
    {
        var children = FollowUpsByParent(carEntries);
        var ids = new HashSet<int>();
        var pending = new Stack<int>([entryId]);
        while (pending.TryPop(out var id))
        {
            if (ids.Add(id))
            {
                foreach (var child in children[id])
                {
                    pending.Push(child.Id);
                }
            }
        }

        return ids;
    }

    private static Entry RootOf(Entry entry, Dictionary<int, Entry> byId)
    {
        var visited = new HashSet<int> { entry.Id };
        while (entry.FollowsEntryId is { } parentId && byId.TryGetValue(parentId, out var parent) && visited.Add(parentId))
        {
            entry = parent;
        }

        return entry;
    }

    private static bool IsLinked(Entry entry, Dictionary<int, Entry> byId) =>
        entry.FollowsEntryId is { } parentId && byId.ContainsKey(parentId);

    private static ILookup<int, Entry> FollowUpsByParent(IEnumerable<Entry> entries) =>
        entries
            .Where(e => e.FollowsEntryId is not null)
            .OrderBy(e => e.Date).ThenBy(e => e.Id)
            .ToLookup(e => e.FollowsEntryId!.Value);

    private static ThreadNode Node(Entry entry, ILookup<int, Entry> children, int depth) =>
        new(entry, children[entry.Id].Select(c => Node(c, children, depth + 1)).ToList(), depth);
}
