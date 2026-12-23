using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ItemObjectJob;

/// <summary>One game of <see cref="ItemObjectJobOptions"/>.</summary>
public sealed class ItemObjectGame
{
    /// <summary>The drawing of an item that neither its name nor its category tells anything about.</summary>
    [Required(AllowEmptyStrings = false)]
    public string UsualObject { get; set; } = string.Empty;

    /// <summary>The drawing by the slug of the category, stronger than the words of the name.</summary>
    public Dictionary<string, string> CategoryObjects { get; } = new(StringComparer.Ordinal);

    /// <summary>The drawing by the slug of the category for an item whose name tells nothing, before <see cref="UsualObject"/>.</summary>
    public Dictionary<string, string> CategoryUsualObjects { get; } = new(StringComparer.Ordinal);

    /// <summary>Words that mean another drawing in this game than in <see cref="ItemObjectJobOptions.ObjectWords"/>: a bolt is cloth here and ammunition there.</summary>
    public Dictionary<string, string[]> ObjectWords { get; } = new(StringComparer.Ordinal);
}
