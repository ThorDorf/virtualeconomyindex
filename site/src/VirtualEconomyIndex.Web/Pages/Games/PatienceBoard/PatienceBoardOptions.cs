using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Games.PatienceBoard;

/// <summary>The <c>PatienceBoard</c> configuration section: well-known items of a game whose market has offers and buy orders.</summary>
public sealed class PatienceBoardOptions
{
    public const string SectionName = "PatienceBoard";

    /// <summary>With fewer items than this there is no board.</summary>
    [Range(2, 40)]
    public int MinimumItemCount { get; set; } = 5;

    /// <summary>By game slug. A game not named has no board.</summary>
    public Dictionary<string, PatienceBoardGame> Games { get; } = new(StringComparer.Ordinal);
}

public sealed class PatienceBoardGame
{
    /// <summary>The item the sentence is about at first.</summary>
    [Required]
    public string FirstItem { get; set; } = string.Empty;

    /// <summary>Items that everybody in the game knows and trades; for rare ones the gap between the two prices says nothing.</summary>
    public IReadOnlyList<string> Items { get; set; } = [];
}
