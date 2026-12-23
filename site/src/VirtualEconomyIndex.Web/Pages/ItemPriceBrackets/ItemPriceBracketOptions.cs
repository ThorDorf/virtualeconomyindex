using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>The lists of one weapon or category within a budget (<c>/{game}/prices/{list}/</c>), such as AK-47 skins under 10 dollars.</summary>
public sealed class ItemPriceBracketOptions
{
    public const string SectionName = "ItemPriceBrackets";

    /// <summary>The items of a list. A short list keeps the lists of two budgets apart.</summary>
    [Range(1, 200)]
    public int ItemCount { get; set; } = 24;

    /// <summary>A list with fewer items than this is not found: a nearly empty page helps nobody.</summary>
    [Range(1, 200)]
    public int MinimumItemCount { get; set; } = 8;

    /// <summary>The lists of each game by its slug, each under the last part of its address.</summary>
    public Dictionary<string, Dictionary<string, ItemPriceBracketDefinition>> Games { get; } = new(StringComparer.Ordinal);

    public static string PathOf(string gameSlug, string listSlug) => $"/{gameSlug}/prices/{listSlug}/";

    /// <summary>The slugs of the lists of a game in their order; empty for a game without.</summary>
    public IReadOnlyList<string> SlugsOf(string gameSlug) => Games.TryGetValue(gameSlug, out var lists)
        ? [.. lists.OrderBy(list => list.Value.SortOrder).Select(list => list.Key)]
        : [];

    /// <summary>The lists of one weapon or category, from the cheapest items to the largest budget.</summary>
    public IReadOnlyList<string> SlugsOf(string gameSlug, string categoryPath) =>
        [.. SlugsOf(gameSlug).Where(listSlug => Games[gameSlug][listSlug].CategoryPath == categoryPath)];
}
