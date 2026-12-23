using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ItemObjectJob;

/// <summary>The section <c>ItemObjects</c> that <see cref="ItemObjectJob"/> reads: which of our own drawings stands for which item.</summary>
public sealed class ItemObjectJobOptions
{
    public const string SectionName = "ItemObjects";

    /// <summary>The drawing of an item, by the words of its name: the drawing, then the words that lead to it. A word also finds its plural.</summary>
    public Dictionary<string, string[]> ObjectWords { get; } = new(StringComparer.Ordinal);

    /// <summary>The colour of a drawing, by the words of the item's name.</summary>
    public Dictionary<string, string[]> ColourWords { get; } = new(StringComparer.Ordinal);

    /// <summary>The colours an item without a colour word gets one of, always the same one for the same name.</summary>
    [MinLength(1)]
    public string[] Colours { get; set; } = [];

    /// <summary>Drawings that look best in one colour unless the name says another, such as gold coins.</summary>
    public Dictionary<string, string> UsualColours { get; } = new(StringComparer.Ordinal);

    /// <summary>The colour in place of one that only the drawings of <see cref="UsualColours"/> with that colour have, such as gold.</summary>
    public Dictionary<string, string> ColourSubstitutes { get; } = new(StringComparer.Ordinal);

    /// <summary>The games whose items get drawings, by slug.</summary>
    public Dictionary<string, ItemObjectGame> Games { get; } = new(StringComparer.Ordinal);

    [Range(1, 10000)]
    public int WriteBatchSize { get; set; } = 1000;
}
