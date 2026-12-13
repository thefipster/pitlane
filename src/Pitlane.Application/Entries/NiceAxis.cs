namespace Pitlane.Application.Entries;

/// <summary>Round axis bounds and gridline values for the Statistics charts.</summary>
internal static class NiceAxis
{
    private static readonly decimal[] Steps = [1m, 2m, 2.5m, 5m, 10m];

    /// <summary>
    /// Bounds that enclose <paramref name="low"/>..<paramref name="high"/> on multiples of a round step
    /// (1, 2, 2.5 or 5 × a power of ten) giving about three intervals, plus the gridlines on those steps.
    /// </summary>
    public static (decimal Low, decimal High, IReadOnlyList<decimal> Ticks) For(decimal low, decimal high)
    {
        var span = high - low;
        if (span <= 0m)
        {
            span = Math.Abs(high) > 0m ? Math.Abs(high) * 0.1m : 1m;
        }

        var raw = span / 3m;
        var magnitude = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)raw)));
        var step = Steps.Select(s => s * magnitude).First(s => s >= raw);

        var bottom = Math.Floor(low / step) * step;
        var top = Math.Ceiling(high / step) * step;
        if (top <= bottom)
        {
            top = bottom + step;
        }

        var ticks = new List<decimal>();
        for (var tick = bottom; tick <= top; tick += step)
        {
            ticks.Add(tick);
        }

        return (bottom, top, ticks);
    }
}
