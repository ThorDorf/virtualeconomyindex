using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>
/// <c>ReferencePrice:PriceMethods:{gameSlug}</c>: how the price of a game is chosen from its offers and sales. Two prices chosen in
/// different ways differ without any move of the market, so the change over 24 hours stays unknown until both ends have the same method.
/// Raise <see cref="Version"/>, or add the game, together with every change of the method.
/// </summary>
public sealed class PriceMethodOptions
{
    [Range(1, int.MaxValue)]
    public int Version { get; set; } = 1;

    /// <summary>When the method went live, if that was before its version was first recorded. Leave it out for a new method: the first run records the time.</summary>
    public DateTimeOffset? SinceUtc { get; set; }
}
