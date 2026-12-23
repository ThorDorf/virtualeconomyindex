using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.FigureShortCodes;

/// <summary>
/// <c>{{figure:name}}</c>: a drawn explanation in place of a paragraph, such as how the median of five prices is found. Each
/// name is one partial view with its words in <c>FigureShortCodesModule.resx</c>; the numbers in it are examples, never live data.
/// </summary>
public sealed class FigureShortCodeResolver : IShortCodeResolver
{
    /// <summary>The figures by the name a text uses.</summary>
    public static IReadOnlyDictionary<string, string> PartialPaths { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["wear-scale"] = "~/Pages/EditorialBlocks/Figures/_WearScale.cshtml",
        ["reference-price"] = "~/Pages/EditorialBlocks/Figures/_ReferencePrice.cshtml",
        ["spread"] = "~/Pages/EditorialBlocks/Figures/_Spread.cshtml",
        ["data-freshness"] = "~/Pages/EditorialBlocks/Figures/_DataFreshness.cshtml",
        ["steam-fee"] = "~/Pages/EditorialBlocks/Figures/_SteamFee.cshtml",
    };

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "figure", StringComparison.Ordinal);
    }

    public ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return ValueTask.FromResult<ShortCodeResult?>(
            invocation.Arguments.Count == 1 && PartialPaths.TryGetValue(invocation.Arguments[0], out var path)
                ? new BlockShortCodeResult(path, invocation.Arguments[0])
                : null);
    }
}
