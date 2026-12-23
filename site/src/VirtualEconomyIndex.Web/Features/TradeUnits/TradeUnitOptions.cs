using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.TradeUnits;

/// <summary>The <c>TradeUnits</c> configuration section: the item that the players of a game pay with, such as the key of Team Fortress 2.</summary>
public sealed class TradeUnitOptions
{
    public const string SectionName = "TradeUnits";

    /// <summary>The slug of that item by game slug. The texts <c>One.&lt;slug&gt;</c>, <c>Many.&lt;slug&gt;</c>, <c>Name.&lt;slug&gt;</c>, <c>Lead.&lt;slug&gt;</c> and <c>Action.&lt;slug&gt;</c> go with it.</summary>
    public Dictionary<string, string> ItemSlugs { get; } = new(StringComparer.Ordinal);

    /// <summary>A price below this many units is not counted in them.</summary>
    [Range(0.01, 10)]
    public decimal MinimumUnits { get; set; } = 0.1m;

    /// <summary>The length of the line of its price on the game hub.</summary>
    [Range(2, 3650)]
    public int HistoryDays { get; set; } = 365;
}
