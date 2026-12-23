using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The <c>HigherOrLower</c> configuration section (<c>Configuration/Web.HigherOrLower.json</c>).</summary>
public sealed class HigherOrLowerOptions
{
    public const string SectionName = "HigherOrLower";

    /// <summary>The game that is played at <see cref="HigherOrLowerPaths.Default"/>; every other one has an address with its slug.</summary>
    [Required]
    public string GameSlug { get; set; } = "cs2";

    /// <summary>The games whose items are compared, by slug. A game is played once it is released.</summary>
    [Required]
    public Dictionary<string, HigherOrLowerGameOptions> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of questions of a round.</summary>
    [Range(1, 50)]
    public int QuestionCount { get; set; } = 10;

    /// <summary>How many times dearer or cheaper the next item is, from the first question to the last.</summary>
    [Required]
    public HigherOrLowerDifficulty Difficulty { get; set; } = new();

    /// <summary>The hour (Coordinated Universal Time) from which the prices of the day before are used; the daily rollup has finished them by then.</summary>
    [Range(0, 23)]
    public int NewPricesFromHourUtc { get; set; } = 3;

    /// <summary>The oldest prices a round may use, in days.</summary>
    [Range(1, 60)]
    public int MaximumPriceAgeDays { get; set; } = 14;
}
