using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>The section <c>Movers</c> (task ING-032; product specification section 3.9, architecture section 8).</summary>
public sealed class MoversJobOptions : IValidatableObject
{
    public const string SectionName = "Movers";

    /// <summary>
    /// <c>Movers:Windows</c>: the window keys to calculate (default <c>24-hours</c>, <c>7-days</c>, <c>30-days</c>). Configuration
    /// binding adds array items to the default list, so a repeated key is ignored (<see cref="EffectiveWindows"/>).
    /// </summary>
    public IList<string> Windows { get; set; } = [MoversWindowKeys.Hours24, MoversWindowKeys.Days7, MoversWindowKeys.Days30];

    /// <summary><c>Movers:ListSize</c>: entries per game, window and direction (default 50).</summary>
    [Range(1, 1000)]
    public int ListSize { get; set; } = 50;

    /// <summary><c>Movers:MinimumPrice</c>: the least reference price of an eligible variant, in dollars (default 1.00).</summary>
    [Range(typeof(decimal), "0", "1000000000")]
    public decimal MinimumPrice { get; set; } = 1.00m;

    /// <summary><c>Movers:MinimumMarketplaces</c>: the fewest marketplaces behind the reference price (default 3).</summary>
    [Range(1, 255)]
    public int MinimumMarketplaces { get; set; } = 3;

    /// <summary><c>Movers:MinimumLiquidityScore</c>: the least liquidity score of an eligible variant (default 40).</summary>
    [Range(0, 100)]
    public int MinimumLiquidityScore { get; set; } = 40;

    /// <summary>The configured window keys without repeats, in the configured order.</summary>
    public IReadOnlyList<string> EffectiveWindows => [.. Windows.Distinct(StringComparer.Ordinal)];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Windows.Count == 0)
        {
            yield return new ValidationResult("Movers:Windows must name at least one window.", [nameof(Windows)]);
        }

        foreach (var window in Windows.Where(window => !MoversWindowKeys.IsValid(window)))
        {
            yield return new ValidationResult(
                $"Movers:Windows holds '{window}', which is not one of {string.Join(", ", MoversWindowKeys.All)}.",
                [nameof(Windows)]);
        }
    }
}
