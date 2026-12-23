using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialBlocks.Figures;

namespace VirtualEconomyIndex.Web.Features.Content.FigureShortCodes;

/// <summary>
/// <c>{{figure:name}}</c>: a drawn explanation in place of a paragraph, such as how the median of five prices is found. Each
/// name is one partial view with its words in <c>FigureShortCodesModule.resx</c>. The numbers in it are examples, except for
/// <c>seller-fees</c>, which draws the configured fees.
/// </summary>
public sealed class FigureShortCodeResolver(IMarketplaceListQuery marketplaceListQuery) : IShortCodeResolver
{
    private const string SellerFeesName = "seller-fees";
    private const string SteamFeeName = "steam-fee";

    /// <summary>The 10 dollars of the figure's title.</summary>
    private const long SteamFeeExampleCents = 10_00;

    /// <summary>The figures by the name a text uses.</summary>
    public static IReadOnlyDictionary<string, string> PartialPaths { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["wear-scale"] = "~/Pages/EditorialBlocks/Figures/_WearScale.cshtml",
        ["float-range"] = "~/Pages/EditorialBlocks/Figures/_FloatRange.cshtml",
        ["case-odds"] = "~/Pages/EditorialBlocks/Figures/_CaseOdds.cshtml",
        ["trade-up"] = "~/Pages/EditorialBlocks/Figures/_TradeUp.cshtml",
        ["reference-price"] = "~/Pages/EditorialBlocks/Figures/_ReferencePrice.cshtml",
        ["spread"] = "~/Pages/EditorialBlocks/Figures/_Spread.cshtml",
        ["data-freshness"] = "~/Pages/EditorialBlocks/Figures/_DataFreshness.cshtml",
        [SteamFeeName] = "~/Pages/EditorialBlocks/Figures/_SteamFee.cshtml",
        [SellerFeesName] = "~/Pages/EditorialBlocks/Figures/_SellerFees.cshtml",
    };

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, "figure", StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        if (invocation.Arguments.Count != 1 || !PartialPaths.TryGetValue(invocation.Arguments[0], out var path))
        {
            return null;
        }

        var name = invocation.Arguments[0];
        object? model = name switch
        {
            SellerFeesName => SellerFees.Create((await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces),
            SteamFeeName => SteamMarketFeeCalculator.FromBuyerPrice(SteamFeeExampleCents, SteamMarketFeeRates.Default),
            _ => name,
        };
        return model is null ? null : new BlockShortCodeResult(path, model);
    }
}
