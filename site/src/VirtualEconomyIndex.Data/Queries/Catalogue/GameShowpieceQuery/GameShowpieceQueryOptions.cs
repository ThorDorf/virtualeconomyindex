using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The section <c>GameShowpieces</c>.</summary>
public sealed class GameShowpieceQueryOptions
{
    public const string SectionName = "GameShowpieces";

    /// <summary>The slug of a famous item by game slug. In player markets the highest price is often a joke offer, so a game should be named here.</summary>
    public Dictionary<string, string> ItemSlugs { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of days of closes.</summary>
    [Range(2, 365)]
    public int HistoryDays { get; set; } = 90;
}
