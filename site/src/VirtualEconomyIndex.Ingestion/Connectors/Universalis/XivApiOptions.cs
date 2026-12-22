using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>The keys of <c>Connectors:XivApi</c> that are not shared: where the names of the items come from.</summary>
public sealed class XivApiOptions
{
    public const string ConnectorName = "XivApi";

    public const string SectionName = "Connectors:XivApi";

    /// <summary>One page of the item sheet; <c>{0}</c> is the last row of the page before.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string ItemsPath { get; set; } = string.Empty;

    /// <summary>The dyes that give a choice of colours: the sheet names one of them, which is not the colour of the item.</summary>
    public IReadOnlyList<int> ItemsOfManyColours { get; set; } = [];
}
