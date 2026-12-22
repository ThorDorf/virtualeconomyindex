namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>One row of the "Constituents" table. <paramref name="Path"/> is null when the item has no served page.</summary>
public sealed record IndexPageConstituentRow(
    string RankText,
    string Name,
    string? Path,
    string WeightText,
    decimal? ReferenceAmount,
    DateTimeOffset? ObservedAt,
    string ChangeText);
