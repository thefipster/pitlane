using Pitlane.Application.Entries;

namespace Pitlane.Web.Components.Entries;

/// <summary>Maps a category to its marker colour token (DESIGN.md "Category markers").</summary>
public static class CategoryStyle
{
    public static string ColorVar(EntryCategory category) => category switch
    {
        EntryCategory.Purchase => "var(--c-purchase)",
        EntryCategory.FuelCharging => "var(--c-fuel)",
        EntryCategory.Insurance => "var(--c-insurance)",
        EntryCategory.Tax => "var(--c-tax)",
        EntryCategory.Repair => "var(--c-repair)",
        EntryCategory.Maintenance => "var(--c-maintenance)",
        EntryCategory.Inspection => "var(--c-inspection)",
        _ => "var(--c-other)",
    };
}
