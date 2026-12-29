using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

/// <summary>
/// <c>/{gameSlug}/tools/profit-calculator/</c>: what is left after every known fee when an item is bought on one marketplace and
/// sold on another (task TLS-011). It opens with a trade that leaves something at the current prices; a visitor can choose other
/// marketplaces and set other prices.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class ProfitCalculatorModel(
    ToolPageContext context,
    ProfitTrades trades,
    ProfitOpening opening,
    IItemPageQuery itemPageQuery,
    ToolItemPicker itemPicker,
    IDisplayFormatter formatter) : ToolPageModel(context)
{
    public const string Slug = "profit-calculator";
    public const string BuyField = "buy";
    public const string SellField = "sell";
    public const string BuyPriceName = "buy-price";
    public const string SellPriceName = "sell-price";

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
        Item = (asked.Length > 0 ? null : (await opening.FindAsync(GameSlug, cancellationToken))?.Item)
            ?? await itemPageQuery.FindAsync(GameSlug, asked.Length > 0 ? asked : Context.Cards.GetExampleItem(GameSlug, ToolSlug), cancellationToken);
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
        if (await trades.FindAsync(GameSlug, variant, Request.Query[BuyField], Request.Query[SellField], cancellationToken) is not { } trade)
        {
            AddFieldError(ToolItemPicker.ItemField, "TooFewMarketplaces", Item!.Item.Name);
            return null;
        }

        var (buying, selling, buy, sell) = trade;
        DescribePage(buying.Max(ask => ask.ObservedAtUtc));
        (BuyMarketplace, SellMarketplace) = (buy.Fee, sell.Fee);
        ToolShop ShopOf(string labelKey, ProfitAsk ask) =>
            Context.Shops.LinkTo(ask.Fee.Slug, Localise(labelKey, ask.Fee.Name), ask.Cents / 100m, GameSlug, Item!.Item.Slug, variant.Slug);
        Shops = new ToolShops(Localise("ShopsLabel"), buy.Fee == sell.Fee ? [ShopOf("BuyPriceLabel", buy)] : [ShopOf("BuyPriceLabel", buy), ShopOf("SellPriceLabel", sell)]);

        BuyOffers = [.. buying.Select(ask => new ProfitOffer(ask.Fee, trades.Calculate(ask.Cents, ask.Cents, ask.Fee, ask.Fee).CostCents, AddressOf(ask.Fee, sell.Fee), ask.Fee == buy.Fee))];
        SellOffers = [.. selling.Select(ask => new ProfitOffer(ask.Fee, trades.Calculate(ask.Cents, ask.Cents, ask.Fee, ask.Fee).ProceedsCents, AddressOf(buy.Fee, ask.Fee), ask.Fee == sell.Fee))];
        Unconfirmed =
        [
            .. new[] { (buy.Fee.Name, IsKnown: ProfitTrades.IsBuyerFeeKnown(buy.Fee)), (sell.Fee.Name, IsKnown: ProfitTrades.IsSellerFeeKnown(sell.Fee)) }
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

        Result = trades.Calculate(buyCents, sellCents, buy.Fee, sell.Fee);
        return null;
    }

    private ToolPrice ReadPrice(string name, string labelKey, ToolMarketplaceFee marketplace, long currentCents, out long cents)
    {
        var text = ToolPriceScale.Read(Request.Query, name) is { Length: > 0 } entered ? entered : ToolPriceScale.TextOf(currentCents);
        var minimumCents = trades.MinimumCents(marketplace);
        if (!ToolInputReader.TryReadMoney(text, minimumCents, out cents))
        {
            AddFieldError(name, "PriceInvalid", formatter.FormatPrice(minimumCents / 100m));
        }

        var position = ToolPriceScale.PositionOf(cents);
        var (lowest, highest) = ToolPriceScale.Around(currentCents, position);
        return new ToolPrice(name, Localise(labelKey, marketplace.Name), text, position, FieldErrors.GetValueOrDefault(name), lowest, highest);
    }

    private string AddressOf(ToolMarketplaceFee buy, ToolMarketplaceFee sell) => ToolItemPicker.Address(TradeFields(buy, sell));

    private KeyValuePair<string, string>[] TradeFields(ToolMarketplaceFee buy, ToolMarketplaceFee sell) =>
        [new(ToolItemPicker.ItemField, Item!.Item.Slug), new(BuyField, buy.Slug), new(SellField, sell.Slug)];
}
