using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>The settings of the last sections of the item page, bound from <c>ItemsRelated</c> (task WEB-023).</summary>
public sealed class ItemsRelatedOptions
{
    public const string SectionName = "ItemsRelated";

    /// <summary>The fewest sentences a data summary may have; with fewer the section is left out.</summary>
    [Range(1, 6)]
    public int MinimumSentences { get; set; }

    /// <summary>The most sentences on an item page (playbook section 3.4).</summary>
    [Range(1, 6)]
    public int ItemMaximumSentences { get; set; }

    /// <summary>The most sentences on a variant page (product specification section 3.5).</summary>
    [Range(1, 6)]
    public int VariantMaximumSentences { get; set; }

    /// <summary>The methodology pages of the numbers on the item page, in the order they are listed.</summary>
    public IReadOnlyList<string> MethodologyPaths { get; set; } = [];

    /// <summary>The same for a game whose item pages show fewer numbers, by game slug.</summary>
    public Dictionary<string, string[]> MethodologyPathsOfGames { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// The article that explains the prices of a game, by game slug. While it is published it stands alone in the place of
    /// <see cref="MethodologyPaths"/>, whose pages are about comparing marketplaces.
    /// </summary>
    public Dictionary<string, string> MethodologyArticles { get; } = new(StringComparer.Ordinal);
}
