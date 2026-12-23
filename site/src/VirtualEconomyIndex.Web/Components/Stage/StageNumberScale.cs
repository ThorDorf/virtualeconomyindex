using System.Globalization;

namespace VirtualEconomyIndex.Web.Components.Stage;

/// <summary>
/// The unit a large number stands in on a stage, so that "81,799,999,999" is read at a glance: "81.8B". The line of the stage is
/// divided by <paramref name="Size"/> too, so that its script prints every day in the same unit.
/// </summary>
/// <param name="Size">What the amounts are divided by.</param>
/// <param name="Suffix">The letter after the number; empty for an amount printed in full.</param>
public sealed record StageNumberScale(decimal Size, string Suffix)
{
    private const int ScaledDecimals = 1;

    private static readonly StageNumberScale Full = new(1m, string.Empty);

    /// <summary>From the largest; an amount below the last limit is printed in full. The limits lie a little below the unit, so that an amount never rounds up to "1,000.0M".</summary>
    private static readonly (decimal Minimum, StageNumberScale Scale)[] Scales =
    [
        (999_950_000m, new(1_000_000_000m, "B")),
        (999_950m, new(1_000_000m, "M")),
        (100_000m, new(1_000m, "K")),
    ];

    /// <summary>How the script of the line prints a day.</summary>
    public StageNumberFormat Format => new(Decimals: Decimals, Suffix: Suffix);

    private int Decimals => Suffix.Length == 0 ? 0 : ScaledDecimals;

    public static StageNumberScale For(decimal amount) =>
        Scales.Where(entry => Math.Abs(amount) >= entry.Minimum).Select(entry => entry.Scale).FirstOrDefault() ?? Full;

    public string Print(decimal amount) =>
        (amount / Size).ToString("N" + Decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) + Suffix;
}
