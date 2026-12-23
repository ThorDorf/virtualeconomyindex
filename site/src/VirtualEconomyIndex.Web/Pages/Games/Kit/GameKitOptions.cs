using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.Kit;

/// <summary>The <c>GameKits</c> configuration section: the slots of the kit on the hub of a game.</summary>
public sealed class GameKitOptions
{
    public const string SectionName = "GameKits";

    /// <summary>The skins to leaf through in one slot.</summary>
    [Range(2, 40)]
    public int ItemsPerSlot { get; set; } = 12;

    /// <summary>Those skins are spread over the prices of this many with the highest listed value, so that they can be bought.</summary>
    [Range(2, 500)]
    public int CandidatesPerSlot { get; set; } = 80;

    /// <summary>The slots of each game, by game slug, in the order they are shown.</summary>
    public Dictionary<string, List<GameKitSlotOptions>> Games { get; } = new(StringComparer.Ordinal);
}

/// <summary>One slot: its name in the texts (<c>Slot.&lt;Key&gt;</c>) and the kinds of item that fit in it, in the words of the source.</summary>
public sealed class GameKitSlotOptions
{
    [Required]
    public string Key { get; set; } = string.Empty;

    [MinLength(1)]
    public List<string> Kinds { get; } = [];
}
