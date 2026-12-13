namespace Pitlane.Application;

internal static class StringExtensions
{
    /// <summary>The trimmed text of an optional input field, or <c>null</c> when it is empty or whitespace only.</summary>
    public static string? TrimToNull(this string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
