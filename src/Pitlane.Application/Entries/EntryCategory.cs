namespace Pitlane.Application.Entries;

/// <summary>The fixed list of entry categories (SPEC §2.2). Stored by name, so never rename a member.</summary>
public enum EntryCategory
{
    Purchase,
    FuelCharging,
    Insurance,
    Tax,
    Repair,
    Maintenance,
    Inspection,
    Other,
}

public static class EntryCategoryExtensions
{
    /// <summary>The name shown in the UI, e.g. <c>Fuel / Charging</c>.</summary>
    public static string DisplayName(this EntryCategory category) => category switch
    {
        EntryCategory.FuelCharging => "Fuel / Charging",
        _ => category.ToString(),
    };
}
