using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The <c>Tools</c> configuration section, with its defaults in <c>Configuration/Web.Tools.json</c>.</summary>
public sealed class ToolsOptions
{
    public const string SectionName = "Tools";

    /// <summary>When true, related-glossary links are shown (the glossary pages must exist first).</summary>
    public bool GlossaryLinksEnabled { get; set; }

    /// <summary>When true, methodology links are shown (the methodology pages must exist first).</summary>
    public bool MethodologyLinksEnabled { get; set; }

    /// <summary>The group of a strip that shows every kind of item, the most valuable first.</summary>
    public const string EveryItem = "popular";

    /// <summary>How many items a strip offers.</summary>
    [Range(1, 50)]
    public int OfferedItems { get; set; } = 30;

    /// <summary>The kinds of items a strip offers in words: category paths by game slug, or <see cref="EveryItem"/>. A game without an entry has none.</summary>
    public IDictionary<string, string[]> ItemGroups { get; } = new Dictionary<string, string[]>(StringComparer.Ordinal);

    /// <summary>The item whose picture stands on the card of each tool and that the tool opens with: item slug by tool slug.</summary>
    public IDictionary<string, string> Pictures { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
}
