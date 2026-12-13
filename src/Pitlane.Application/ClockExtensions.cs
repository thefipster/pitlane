namespace Pitlane.Application;

/// <summary>"Today" from the app's one clock, the registered <see cref="TimeProvider"/>.</summary>
public static class ClockExtensions
{
    /// <summary>The local calendar date of the clock.</summary>
    public static DateOnly Today(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
