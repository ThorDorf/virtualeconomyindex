namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>The window keys of movers snapshots (PROD-8). Stored as text in <see cref="MoversSnapshot.WindowKey"/>.</summary>
public static class MoversWindowKeys
{
    public const string Hours24 = "24-hours";

    public const string Days7 = "7-days";

    public const string Days30 = "30-days";

    public static IReadOnlyList<string> All { get; } = [Hours24, Days7, Days30];

    public static bool IsValid(string windowKey) => All.Contains(windowKey, StringComparer.Ordinal);
}
