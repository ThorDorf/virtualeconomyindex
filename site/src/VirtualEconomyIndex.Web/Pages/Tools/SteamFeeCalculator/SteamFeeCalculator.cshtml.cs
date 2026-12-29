using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Tools.SteamFeeCalculator;

/// <summary>
/// <c>/{gameSlug}/tools/steam-fee-calculator/</c>: the exact Steam Market fee in both directions (task TLS-007), at a price the
/// visitor sets with a slider or takes from an item.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class SteamFeeCalculatorModel(
    ToolPageContext context,
    IDisplayFormatter formatter,
    IItemPageQuery itemPageQuery,
    ToolItemPicker itemPicker,
    IOptions<SteamMarketFeeOptions> feeOptions) : ToolPageModel(context)
{
    public const string Slug = "steam-fee-calculator";
    public const string ModeField = "mode";
    public const string AmountField = "amount";
    public const string SellerReceivesMode = "seller-receives";

    public override string ToolSlug => Slug;

    public SteamMarketFeeRates Rates { get; } = feeOptions.Value.ToRates();

    /// <summary>Whether the price is what the seller wants to keep, and not what the buyer pays.</summary>
    public bool IsSellerAmount { get; private set; }

    /// <summary>The price field.</summary>
    public ToolPrice Price { get; private set; } = new(AmountField, string.Empty, string.Empty, 0);

    /// <summary>The item the price comes from; null when the configured one is not in the catalogue.</summary>
    public ItemPageReadModel? Item { get; private set; }

    public ToolStrip? Strip { get; private set; }

    /// <summary>The result, or null when the price is wrong.</summary>
    public SteamFeeCalculatorResult? Result { get; private set; }

    /// <summary>The highest price Steam allows when the shown one stands there, otherwise null.</summary>
    public long? HighestBuyerPriceCents { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await PrepareToolPageAsync(cancellationToken) is { } notFound)
        {
            return notFound;
        }

        DescribePage();
        IsSellerAmount = Request.Query[ModeField] == SellerReceivesMode;
        Item = await itemPageQuery.FindAsync(GameSlug, Request.Query[ToolItemPicker.ItemField], cancellationToken)
            ?? await itemPageQuery.FindAsync(GameSlug, Context.Cards.GetExampleItem(GameSlug, ToolSlug), cancellationToken);

        var minimumCents = IsSellerAmount ? MoneyAmountParser.MinimumCents : SteamMarketFeeCalculator.MinimumBuyerPriceCents(Rates);
        var highestSplit = SteamMarketFeeCalculator.FromBuyerPrice((long)(feeOptions.Value.MaximumBuyerPriceDollars * 100m), Rates);
        var maximumCents = IsSellerAmount ? highestSplit.SellerReceivesCents : highestSplit.BuyerPaysCents;
        var itemCents = Item?.DefaultVariant()?.ReferencePrice is { } price ? CentRounding.RoundHalfUp(price.Amount * 100m) : 0;
        var startCents = Math.Clamp(itemCents, minimumCents, maximumCents);

        // Steam cannot charge every amount, so the price of an item becomes the nearest one below that it can.
        var text = ToolPriceScale.Read(Request.Query, AmountField)
            ?? ToolPriceScale.TextOf(IsSellerAmount ? startCents : SteamMarketFeeCalculator.FromBuyerPrice(startCents, Rates).BuyerPaysCents);
        if (ToolInputReader.TryReadMoney(text, minimumCents, out var cents))
        {
            if (cents >= maximumCents)
            {
                (cents, text) = (maximumCents, ToolPriceScale.TextOf(maximumCents));
                HighestBuyerPriceCents = highestSplit.BuyerPaysCents;
            }

            var split = IsSellerAmount
                ? SteamMarketFeeCalculator.FromSellerProceeds(cents, Rates)
                : SteamMarketFeeCalculator.FromBuyerPrice(cents, Rates);
            Result = new SteamFeeCalculatorResult(split, !IsSellerAmount && split.BuyerPaysCents < cents ? cents : null);
            if (ToolPriceScale.IsFormRequest(Request.Query))
            {
                return Redirect(Metadata.CanonicalPath + ToolItemPicker.Address([.. ItemFields(), .. ModeFields(IsSellerAmount), new(AmountField, ToolPriceScale.TextOf(cents))]));
            }
        }
        else
        {
            AddFieldError(AmountField, "AmountInvalid", formatter.FormatPrice(minimumCents / 100m));
        }

        var position = ToolPriceScale.PositionOf(cents);
        var (lowest, highest) = itemCents == 0 ? (0, ToolPriceScale.Steps) : ToolPriceScale.Around(startCents, position);
        Price = new ToolPrice(AmountField, Localise(IsSellerAmount ? "SellerWants" : "BuyerPays"), text, position, FieldErrors.GetValueOrDefault(AmountField), lowest, Math.Min(highest, ToolPriceScale.PositionOf(maximumCents)));
        if (Item is not null)
        {
            await FindShopsAsync(Item, Item.DefaultVariant(), cancellationToken);
        }

        Strip = await itemPicker.GetStripAsync(new ToolItemChoice(GameSlug, Item?.Item.Slug, ModeFields(IsSellerAmount)), Request.Query, cancellationToken);
        return Page();
    }

    /// <summary>The same price as what the seller keeps, or as what the buyer pays.</summary>
    public string AddressOfMode(bool isSellerAmount) => ToolItemPicker.Address([.. ItemFields(), .. ModeFields(isSellerAmount), new(AmountField, Price.Text)]);

    private KeyValuePair<string, string>[] ItemFields() => Item is null ? [] : [new(ToolItemPicker.ItemField, Item.Item.Slug)];

    private static KeyValuePair<string, string>[] ModeFields(bool isSellerAmount) => isSellerAmount ? [new(ModeField, SellerReceivesMode)] : [];
}
