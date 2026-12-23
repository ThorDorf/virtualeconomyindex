using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>
/// <c>HigherOrLower:Difficulty</c>: the dearer item of a pair costs so many times the cheaper one. A round starts with prices far
/// apart and ends with prices close together; the limits in between lie on a straight line.
/// </summary>
public sealed class HigherOrLowerDifficulty
{
    [Range(1, 1000000)]
    public decimal FirstMinimumRatio { get; set; } = 2.2m;

    [Range(1, 1000000)]
    public decimal FirstMaximumRatio { get; set; } = 7m;

    /// <summary>No pair of a round is ever closer together than this.</summary>
    [Range(1.01, 1000000)]
    public decimal LastMinimumRatio { get; set; } = 1.18m;

    [Range(1.01, 1000000)]
    public decimal LastMaximumRatio { get; set; } = 1.8m;

    /// <summary>The same answer is right at most this many times in a row, while another item is left.</summary>
    [Range(1, 50)]
    public int SameAnswerAtMost { get; set; } = 3;
}
