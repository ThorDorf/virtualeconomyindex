using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.GameReleaseJob;

/// <summary>The section <c>GameRelease</c>: the games that show themselves once their prices are there.</summary>
public sealed class GameReleaseJobOptions : IValidatableObject
{
    public const string SectionName = "GameRelease";

    /// <summary>The conditions by game slug.</summary>
    public Dictionary<string, GameReleaseConditions> Games { get; } = new(StringComparer.Ordinal);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (gameSlug, conditions) in Games)
        {
            // Without a known price nothing would tell a wrong unit or a shifted item number from a good answer.
            if (conditions.MinimumPricedItems < 1 || conditions.MaximumPriceAgeMinutes < 1 || conditions.PlausiblePrices.Count == 0
                || conditions.PlausiblePrices.Values.Any(range => range.Minimum <= 0m || range.Maximum < range.Minimum))
            {
                yield return new ValidationResult($"GameRelease:Games:{gameSlug} needs a number of items, an age and at least one plausible price range.", [nameof(Games)]);
            }
        }
    }
}

/// <summary>What must be true before a game is shown.</summary>
public sealed class GameReleaseConditions
{
    /// <summary>This many items need a fresh price and a page.</summary>
    public int MinimumPricedItems { get; set; }

    /// <summary>A price counts as fresh when its source confirmed it at most this long ago.</summary>
    public int MaximumPriceAgeMinutes { get; set; }

    /// <summary>Well-known items by name, with the range their price must be in, in the currency the game is stored in. All must hold.</summary>
    public Dictionary<string, PlausiblePriceRange> PlausiblePrices { get; } = new(StringComparer.Ordinal);
}

/// <summary>The lowest and the highest price an item can plausibly have.</summary>
public sealed class PlausiblePriceRange
{
    public decimal Minimum { get; set; }

    public decimal Maximum { get; set; }
}
