using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.Classes;

/// <summary>
/// The <c>Pages:ItemLists:Classes</c> configuration section (task WEB-025): what the filters of the sticker and agent lists
/// offer. Every value is written as it stands in the item names, in the order of the control; an empty list offers no filter.
/// </summary>
public sealed class ClassListOptions
{
    public const string SectionName = "Pages:ItemLists:Classes";

    /// <summary>The category path of the lists with the tournament, team and finish filters.</summary>
    [Required]
    public string StickerCategoryPath { get; set; } = "stickers";

    /// <summary>The category path of the list with the faction filter.</summary>
    [Required]
    public string AgentCategoryPath { get; set; } = "agents";

    public IList<string> Tournaments { get; init; } = [];

    public IList<string> Teams { get; init; } = [];

    public IList<string> Finishes { get; init; } = [];

    public IList<string> Factions { get; init; } = [];
}
