using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

/// <summary>The <c>Tools:ItemSuggestions</c> configuration section, with its defaults in <c>Configuration/Web.ToolsItemSuggestions.json</c>.</summary>
public sealed class ToolItemSuggestionsOptions
{
    public const string SectionName = "Tools:ItemSuggestions";

    /// <summary>The most suggestions one response holds. The search query accepts 1 to 50.</summary>
    [Range(1, 50)]
    public int ResultLimit { get; set; }

    /// <summary>The shortest text that is searched; a shorter <c>q</c> gets an empty list.</summary>
    [Range(1, 80)]
    public int MinimumTextLength { get; set; }

    /// <summary>The longest text that is searched; a longer <c>q</c> gets an empty list.</summary>
    [Range(1, 200)]
    public int MaximumTextLength { get; set; }

    /// <summary>The browser and shared cache lifetime of a response, and the output cache duration.</summary>
    [Range(1, int.MaxValue)]
    public int MaximumAgeSeconds { get; set; }
}
