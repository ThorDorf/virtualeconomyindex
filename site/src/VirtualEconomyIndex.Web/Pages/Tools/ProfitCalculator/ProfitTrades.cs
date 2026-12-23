using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>The lowest price of an item on one marketplace.</summary>
internal sealed record ProfitAsk(ToolMarketplaceFee Fee, long Cents, DateTime ObservedAtUtc);

/// <summary>The marketplaces an item can be bought and sold on, the best first, and the chosen trade.</summary>
internal sealed record ProfitTrade(IReadOnlyList<ProfitAsk> Buying, IReadOnlyList<ProfitAsk> Selling, ProfitAsk Buy, ProfitAsk Sell);

/// <summary>Finds the best trade of an item at the current prices.</summary>
public sealed class ProfitTrades(
    IToolMarketplaceFeeProvider feeProvider,
    ICalculatorPricesQuery calculatorPricesQuery,
    IOptions<SteamMarketFeeOptions> steamFeeOptions,
    IOptions<ToolsOptions> toolsOptions)
{
    private readonly SteamMarketFeeRates steamRates = steamFeeOptions.Value.ToRates();

    /// <summary>The best trade, on the asked marketplaces when they have the item; null when it is on fewer than two.</summary>
    internal async Task<ProfitTrade?> FindAsync(string gameSlug, ItemPageVariantReadModel variant, string? buySlug, string? sellSlug, CancellationToken cancellationToken)
    {
        var prices = await calculatorPricesQuery.GetAsync(new CalculatorPricesRequest(gameSlug, [variant.Identifier], []), cancellationToken);
        bool IsNear(long cents, decimal percent) => variant.ReferencePrice is not { Amount: > 0m } reference
            || Math.Max(cents / 100m, reference.Amount) <= Math.Min(cents / 100m, reference.Amount) * (1m + (percent / 100m));
        var asks = (prices is { Variants.Count: > 0 } ? prices.Variants[0].Marketplaces : [])
            .Select(price => (Fee: feeProvider.FindBySlug(price.MarketplaceSlug), Cents: CentRounding.RoundHalfUp(price.LowestAsk.Amount * 100m), price.LowestAsk.ObservedAtUtc))
            .Where(ask => ask.Fee is not null && ask.Cents >= MinimumCents(ask.Fee) && ask.Cents <= MoneyAmountParser.MaximumCents && IsNear(ask.Cents, toolsOptions.Value.MaximumAskDistancePercent))
            .Select(ask => new ProfitAsk(ask.Fee!, ask.Cents, ask.ObservedAtUtc))
            .ToList();
        if (asks.Count < 2)
        {
            return null;
        }

        var buying = asks.OrderBy(ask => Calculate(ask.Cents, ask.Cents, ask.Fee, ask.Fee).CostCents).ToList();
        var selling = asks.OrderByDescending(ask => Calculate(ask.Cents, ask.Cents, ask.Fee, ask.Fee).ProceedsCents).ToList();

        // The page opens with the best trade at confirmed prices whose fees are all known. Money that cannot leave Steam is no profit to open with.
        var asked = (Buy: buying.FindAll(ask => IsAsked(buySlug, ask.Fee)), Sell: selling.FindAll(ask => IsAsked(sellSlug, ask.Fee)));
        var (buy, sell) = (from buyer in asked.Buy.Count > 0 ? asked.Buy : buying
                           from seller in asked.Sell.Count > 0 ? asked.Sell : selling
                           where buyer.Fee != seller.Fee || (asked.Buy.Count > 0 && asked.Sell.Count > 0)
                           orderby IsNear(buyer.Cents, toolsOptions.Value.ConfirmedAskDistancePercent) && IsNear(seller.Cents, toolsOptions.Value.ConfirmedAskDistancePercent) descending,
                               IsBuyerFeeKnown(buyer.Fee) && IsSellerFeeKnown(seller.Fee) descending,
                               seller.Fee.Schedule.FeeModel == MarketplaceFeeModel.SteamExact,
                               Calculate(buyer.Cents, seller.Cents, buyer.Fee, seller.Fee).ProfitCents descending
                           select (buyer, seller)).First();
        return new ProfitTrade(buying, selling, buy, sell);
    }

    internal static bool IsBuyerFeeKnown(ToolMarketplaceFee marketplace) =>
        marketplace.Schedule.FeeModel == MarketplaceFeeModel.SteamExact || marketplace.Schedule.BuyerFeePercent is not null;

    internal static bool IsSellerFeeKnown(ToolMarketplaceFee marketplace) =>
        marketplace.Schedule.FeeModel == MarketplaceFeeModel.SteamExact || marketplace.Schedule.SellerFeePercent is not null;

    internal MarketplaceProfitResult Calculate(long buyCents, long sellCents, ToolMarketplaceFee buy, ToolMarketplaceFee sell) =>
        MarketplaceProfitCalculator.Calculate(new MarketplaceProfitInput(buyCents, sellCents, buy.Schedule, sell.Schedule, IncludeWithdrawal: false, 1, steamRates));

    internal long MinimumCents(ToolMarketplaceFee marketplace) =>
        marketplace.Schedule.FeeModel == MarketplaceFeeModel.SteamExact ? SteamMarketFeeCalculator.MinimumBuyerPriceCents(steamRates) : MoneyAmountParser.MinimumCents;

    private static bool IsAsked(string? slug, ToolMarketplaceFee marketplace) => string.Equals(slug, marketplace.Slug, StringComparison.OrdinalIgnoreCase);
}
