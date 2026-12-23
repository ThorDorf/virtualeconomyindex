using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>The games with price history pages, by slug, from the section <c>PriceHistory</c>.</summary>
public sealed class PriceHistoryOptions
{
    public const string SectionName = "PriceHistory";

    /// <summary>The pause between two requests of a whole history.</summary>
    [Range(0, 60)]
    public int RequestSecondsBetweenItems { get; set; }

    [ValidateEnumeratedItems]
    public IEnumerable<PriceHistoryGameOptions> Settings => Games.Values;

    public Dictionary<string, PriceHistoryGameOptions> Games { get; } = new(StringComparer.OrdinalIgnoreCase);
}
