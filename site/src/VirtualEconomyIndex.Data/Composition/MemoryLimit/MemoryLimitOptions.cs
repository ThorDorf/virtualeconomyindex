using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Data.Composition.MemoryLimit;

/// <summary>How much of .NET's memory the program may use before it is cleared up. The program itself needs about 200 megabytes on top.</summary>
public sealed class MemoryLimitOptions : IValidatableObject
{
    public const string SectionName = "MemoryLimit";

    /// <summary>With more than this in use, everything that is no longer needed is given back at once.</summary>
    [Range(32, 4096)]
    public int CollectAboveMegabytes { get; set; } = 170;

    /// <summary>When more than this is left after that, the least recently used cached answers are dropped.</summary>
    [Range(16, 4096)]
    public int KeepAtMostMegabytes { get; set; } = 120;

    /// <summary>Clearing up stops every page for a moment, so it happens at most this often.</summary>
    [Range(0, 3600)]
    public int MinimumSecondsBetween { get; set; } = 20;

    /// <summary>The share of the cached answers that is dropped each time.</summary>
    [Range(1, 100)]
    public int DroppedAnswersPercent { get; set; } = 50;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (KeepAtMostMegabytes > CollectAboveMegabytes)
        {
            yield return new ValidationResult(
                "KeepAtMostMegabytes must not be larger than CollectAboveMegabytes.",
                [nameof(KeepAtMostMegabytes), nameof(CollectAboveMegabytes)]);
        }
    }
}
