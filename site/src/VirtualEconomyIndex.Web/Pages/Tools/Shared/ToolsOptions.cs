using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The <c>Tools</c> configuration section, with its defaults in <c>Configuration/Web.Tools.json</c>.</summary>
public sealed class ToolsOptions
{
    public const string SectionName = "Tools";

    /// <summary>The group of a strip that shows every kind of item, the most valuable first.</summary>
    public const string EveryItem = "popular";

    /// <summary>How many items a strip offers.</summary>
    [Range(1, 50)]
    public int OfferedItems { get; set; } = 30;

    /// <summary>How many marketplaces a tool offers to buy an item on.</summary>
    [Range(1, 10)]
    public int OfferedShops { get; set; } = 4;

    /// <summary>How far, in percent of the lower one, an ask may be from the reference price; one further away is a joke or a mistake and is left out.</summary>
    [Range(1, 1000)]
    public decimal MaximumAskDistancePercent { get; set; } = 100m;

    /// <summary>How far an ask may be from the reference price for a page to open with it.</summary>
    [Range(1, 1000)]
    public decimal ConfirmedAskDistancePercent { get; set; } = 30m;

    /// <summary>The kinds of items a strip offers in words: category paths by game slug, or <see cref="EveryItem"/>. A game without an entry has none.</summary>
    public IDictionary<string, string[]> ItemGroups { get; } = new Dictionary<string, string[]>(StringComparer.Ordinal);

    /// <summary>The item whose picture stands on the card of each tool and that the tool opens with: item slug by game slug and tool slug.</summary>
    public IDictionary<string, Dictionary<string, string>> Pictures { get; } = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

    /// <summary>Tools of a game that stand on another page, such as a price list, by game slug; they follow its tool pages in the overview.</summary>
    public IDictionary<string, LinkedToolOptions[]> LinkedTools { get; } = new Dictionary<string, LinkedToolOptions[]>(StringComparer.Ordinal);
}
