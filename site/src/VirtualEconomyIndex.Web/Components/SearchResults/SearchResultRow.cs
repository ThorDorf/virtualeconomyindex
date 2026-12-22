namespace VirtualEconomyIndex.Web.Components.SearchResults;

/// <summary>One result. <paramref name="Price"/> and <paramref name="ChangePercent"/> (7 days) are null where the type has none; <paramref name="ObservedAt"/> is when the price was calculated (DATA-3).</summary>
public sealed record SearchResultRow(
    string Name,
    string Url,
    string? ImageKey,
    string TypeLabel,
    decimal? Price,
    decimal? ChangePercent,
    DateTimeOffset? ObservedAt = null);
