using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob;

/// <summary>The section <c>MagicTheGatheringPrintings</c>: which printings of a followed card are kept beside the one the site follows.</summary>
public sealed class MagicTheGatheringPrintingsOptions
{
    public const string SectionName = "MagicTheGatheringPrintings";

    /// <summary>The most printings kept per card; of a card with more, the cheapest, the dearest and others between them.</summary>
    [Range(2, 100)]
    public int MaximumShown { get; set; }

    /// <summary>The Scryfall kinds of set left out, such as <c>memorabilia</c>, whose cards may not be played.</summary>
    public List<string> ExcludedSetTypes { get; } = [];
}
