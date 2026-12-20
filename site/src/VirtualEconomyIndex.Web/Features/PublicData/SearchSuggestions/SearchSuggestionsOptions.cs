using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.PublicData.SearchSuggestions;

/// <summary>The <c>PublicData:SearchSuggestions</c> configuration section, with its defaults in <c>Configuration/Web.SearchSuggestions.json</c>.</summary>
public sealed class SearchSuggestionsOptions
{
    public const string SectionName = "PublicData:SearchSuggestions";

    /// <summary>The most suggestions in all groups together. The search query accepts 1 to 50.</summary>
    [Range(1, 50)]
    public int MaximumOptions { get; set; } = 8;
}
