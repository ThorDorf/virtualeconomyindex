using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>
/// <c>/{gameSlug}/tools/profit-calculator/</c>: what is left after every known fee when an item is bought on one marketplace and
/// sold on another (task TLS-011). It opens with the best trade of the item at the current prices; a visitor can choose other
/// marketplaces and set other prices.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class ProfitCalculatorModel(
    ToolPageContext context,
    IToolMarketplaceFeeProvider feeProvider,
    ICalculatorPricesQuery calculatorPricesQuery,
    IItemPageQuery itemPageQuery,
    ToolItemPicker itemPicker,
    IDisplayFormatter formatter,
    IOptions<SteamMarketFeeOptions> steamFeeOptions,
    IOptions<ToolsOptions> toolsOptions) : ToolPageModel(context)
{
    public const string Slug = "profit-calculator";
    public const string BuyField = "buy";
    public const string SellField = "sell";
    public const string BuyPriceName = "buy-price";
    public const string SellPriceName = "sell-price";

    private readonly SteamMarketFeeRates steamRates = steamFeeOptions.Value.ToRates();

    public override string ToolSlug => Slug;

    public ItemPageReadModel? Item { get; private set; }

    public ItemPageVariantReadModel? Variant { get; private set; }

    public ToolStrip? Strip { get; private set; }

    /// <summary>The marketplaces to buy on, the cheapest first.</summary>
    public IReadOnlyList<ProfitOffer> BuyOffers { get; private set; } = [];

    /// <summary>The marketplaces to sell on, the one that leaves most first.</summary>
    public IReadOnlyList<ProfitOffer> SellOffers { get; private set; } = [];

    public ToolMarketplaceFee? BuyMarketplace { get; private set; }

    public ToolMarketplaceFee? SellMarketplace { get; private set; }

    public ToolPrice BuyPrice { get; private set; } = new(BuyPriceName, string.Empty, string.Empty, 0);

    public ToolPrice SellPrice { get; private set; } = new(SellPriceName, string.Empty, string.Empty, 0);

    /// <summary>The marketplaces of this trade whose fee is not confirmed and therefore left out.</summary>
    public IReadOnlyList<string> Unconfirmed { get; private set; } = [];

    /// <summary>The result, or null when a price is wrong or the item is on fewer than two marketplaces.</summary>
    public MarketplaceProfitResult? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        var asked = Request.Query[ToolItemPicker.ItemField].ToString();
        Item = await itemPageQuery.FindAsync(GameSlug, asked.Length > 0 ? asked : Context.Cards.GetExampleItem(GameSlug, ToolSlug), cancellationToken);
        Variant = Item?.DefaultVariant();
        if (Variant is null)
        {
            AddFieldError(ToolItemPicker.ItemField, "ItemUnknown");
        }
        else if (await CalculateAsync(Variant, cancellationToken) is { } redirect)
        {
            return redirect;
        }

        Strip = await itemPicker.GetStripAsync(new ToolItemChoice(GameSlug, Item?.Item.Slug, []), Request.Query, cancellationToken);
        return Page();
    }

    private async Task<IActionResult?> CalculateAsync(ItemPageVariantReadModel variant, CancellationToken cancellationToken)
    {
        var prices = await calculatorPricesQuery.GetAsync(new CalculatorPricesRequest(GameSlug, [variant.Identifier], []), cancellationToken);
        bool IsNear(long cents, decimal percent) => variant.ReferencePrice is not { Amount: > 0m } reference
            || Math.Max(cents / 100m, reference.Amount) <= Math.Min(cents / 100m, reference.Amount) * (1m + (percent / 100m));
        var asks = (prices is { Variants.Count: > 0 } ? prices.Variants[0].Marketplaces : [])
            .Select(price => (Fee: feeProvider.FindBySlug(price.MarketplaceSlug), Cents: CentRounding.RoundHalfUp(price.LowestAsk.Amount * 100m), price.LowestAsk.ObservedAtUtc))
            .Where(ask => ask.Fee is not null && ask.Cents >= MinimumCents(ask.Fee) && ask.Cents <= MoneyAmountParser.MaximumCents && IsNear(ask.Cents, toolsOptions.Value.MaximumAskDistancePercent))
            .Select(ask => (Fee: ask.Fee!, ask.Cents, ask.ObservedAtUtc))
            .ToList();
        if (asks.Count < 2)
        {
            AddFieldError(ToolItemPicker.ItemField, "TooFewMarketplaces", Item!.Item.Name);
            return null;
        }

        DescribePage(asks.Max(ask => ask.ObservedAtUtc));
        var buying = asks.OrderBy(ask => Trade(ask.Cents, ask.Cents, ask.Fee, ask.Fee).CostCents).ToList();
        var selling = asks.OrderByDescending(ask => Trade(ask.Cents, ask.Cents, ask.Fee, ask.Fee).ProceedsCents).ToList();

        // The page opens with the best trade at confirmed prices whose fees are all known. Money that cannot leave Steam is no profit to open with.
        var asked = (Buy: buying.FindAll(ask => IsAsked(BuyField, ask.Fee)), Sell: selling.FindAll(ask => IsAsked(SellField, ask.Fee)));
        var (buy, sell) = (from buyer in asked.Buy.Count > 0 ? asked.Buy : buying
                           from seller in asked.Sell.Count > 0 ? asked.Sell : selling
                           where buyer.Fee != seller.Fee || (asked.Buy.Count > 0 && asked.Sell.Count > 0)
                           orderby IsNear(buyer.Cents, toolsOptions.Value.ConfirmedAskDistancePercent) && IsNear(seller.Cents, toolsOptions.Value.ConfirmedAskDistancePercent) descending,
                               IsBuyerFeeKnown(buyer.Fee) && IsSellerFeeKnown(seller.Fee) descending,
                               seller.Fee.Schedule.FeeModel == MarketplaceFeeModel.SteamExact,
                               Trade(buyer.Cents, seller.Cents, buyer.Fee, seller.Fee).ProfitCents descending
                           select (buyer, seller)).First();
        (BuyMarketplace, SellMarketplace) = (buy.Fee, sell.Fee);

        BuyOffers = [.. buying.Select(ask => new ProfitOffer(ask.Fee, Trade(ask.Cents, ask.Cents, ask.Fee, ask.Fee).CostCents, AddressOf(ask.Fee, sell.Fee), ask.Fee == buy.Fee))];
        SellOffers = [.. selling.Select(ask => new ProfitOffer(ask.Fee, Trade(ask.Cents, ask.Cents, ask.Fee, ask.Fee).ProceedsCents, AddressOf(buy.Fee, ask.Fee), ask.Fee == sell.Fee))];
        Unconfirmed =
        [
            .. new[] { (buy.Fee.Name, IsKnown: IsBuyerFeeKnown(buy.Fee)), (sell.Fee.Name, IsKnown: IsSellerFeeKnown(sell.Fee)) }
                .Where(side => !side.IsKnown)
                .Select(side => side.Name)
                .Distinct(),
        ];

        BuyPrice = ReadPrice(BuyPriceName, "BuyPriceLabel", buy.Fee, buy.Cents, out var buyCents);
        SellPrice = ReadPrice(SellPriceName, "SellPriceLabel", sell.Fee, sell.Cents, out var sellCents);
        if (HasFieldErrors)
        {
            return null;
        }

        if (ToolPriceScale.IsFormRequest(Request.Query))
        {
            var own = new List<KeyValuePair<string, string>>(TradeFields(buy.Fee, sell.Fee));
            if (buyCents != buy.Cents)
            {
                own.Add(new(BuyPriceName, BuyPrice.Text));
            }

            if (sellCents != sell.Cents)
            {
                own.Add(new(SellPriceName, SellPrice.Text));
            }

            return Redirect(Metadata.CanonicalPath + ToolItemPicker.Address(own));
        }

        Result = Trade(buyCents, sellCents, buy.Fee, sell.Fee);
        return null;
    }

    private static bool IsBuyerFeeKnown(ToolMarketplaceFee marketplace) =>
        marketplace.Schedule.FeeModel == MarketplaceFeeModel.SteamExact || marketplace.Schedule.BuyerFeePercent is not null;

    private static bool IsSellerFeeKnown(ToolMarketplaceFee marketplace) =>
        marketplace.Schedule.FeeModel == MarketplaceFeeModel.SteamExact || marketplace.Schedule.SellerFeePercent is not null;

    private MarketplaceProfitResult Trade(long buyCents, long sellCents, ToolMarketplaceFee buy, ToolMarketplaceFee sell) =>
        MarketplaceProfitCalculator.Calculate(new MarketplaceProfitInput(buyCents, sellCents, buy.Schedule, sell.Schedule, IncludeWithdrawal: false, 1, steamRates));

    private bool IsAsked(string field, ToolMarketplaceFee marketplace) => string.Equals(Request.Query[field], marketplace.Slug, StringComparison.OrdinalIgnoreCase);

    private long MinimumCents(ToolMarketplaceFee marketplace) =>
        marketplace.Schedule.FeeModel == MarketplaceFeeModel.SteamExact ? SteamMarketFeeCalculator.MinimumBuyerPriceCents(steamRates) : MoneyAmountParser.MinimumCents;

    private ToolPrice ReadPrice(string name, string labelKey, ToolMarketplaceFee marketplace, long currentCents, out long cents)
    {
        var text = ToolPriceScale.Read(Request.Query, name) is { Length: > 0 } entered ? entered : ToolPriceScale.TextOf(currentCents);
        var minimumCents = MinimumCents(marketplace);
        if (!ToolInputReader.TryReadMoney(text, minimumCents, out cents))
        {
            AddFieldError(name, "PriceInvalid", formatter.FormatPrice(minimumCents / 100m));
        }

        return new ToolPrice(name, Localise(labelKey, marketplace.Name), text, ToolPriceScale.PositionOf(cents), FieldErrors.GetValueOrDefault(name));
    }

    private string AddressOf(ToolMarketplaceFee buy, ToolMarketplaceFee sell) => ToolItemPicker.Address(TradeFields(buy, sell));

    private KeyValuePair<string, string>[] TradeFields(ToolMarketplaceFee buy, ToolMarketplaceFee sell) =>
        [new(ToolItemPicker.ItemField, Item!.Item.Slug), new(BuyField, buy.Slug), new(SellField, sell.Slug)];
}
