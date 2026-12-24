using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardSelling;

/// <summary>
/// "Where can I sell this?", for somebody who found a Pokémon card in a box: what is left after eBay's fee and what a card shop pays.
/// Null for every other item and for a card without a price of today.
/// </summary>
public sealed class TradingCardSellingSection(
    IOptions<TradingCardSellingOptions> options,
    IDisplayFormatter formatter,
    IStringLocalizer<TradingCardSellingSection> text) : IPageSection<ItemPageContext>
{
    /// <summary>After the question which card it is, before the other cards.</summary>
    public int Order => 342;

    public string PartialPath => "~/Pages/Items/TradingCardSelling/_TradingCardSelling.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (item.Game.Slug != TradingCardGames.Pokemon
            || context.SelectedVariant is not { LowestPrice: not null, ReferencePrice.Amount: var price }
            || SealedTradingCardProduct.TryRead(item.Item.AttributesJson) is not null
            || GameAttributeSerializer.Deserialize<PokemonCard>(item.Item.AttributesJson) is not { CardName.Length: > 0 })
        {
            return ValueTask.FromResult<object?>(null);
        }

        var settings = options.Value;
        var soldUrl = settings.EbaySoldUrlTemplate.Replace(
            "{query}",
            Uri.EscapeDataString(EbaySearchLinkBuilder.SearchWords(item.Item.Name, item.Item.AttributesJson)),
            StringComparison.Ordinal);
        return ValueTask.FromResult<object?>(price < settings.MinimumPrice
            ? new TradingCardSellingModel([], soldUrl)
            : new TradingCardSellingModel(
                [
                    new(text["Ebay"].Value, text["About", formatter.FormatPrice(AfterEbay(price, settings))].Value, text["EbayNote"].Value),
                    new(
                        text["Shop"].Value,
                        text["Between", formatter.FormatPrice(price * settings.ShopLowestPercent / 100m), formatter.FormatPrice(price * settings.ShopHighestPercent / 100m)].Value,
                        text["ShopNote"].Value),
                ],
                soldUrl));
    }

    /// <summary>What eBay leaves of a sale, before postage.</summary>
    public static decimal AfterEbay(decimal price, TradingCardSellingOptions settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var belowLimit = Math.Min(price, settings.EbayFeeLimit);
        return price - (belowLimit * settings.EbayFeePercent / 100m) - ((price - belowLimit) * settings.EbayFeePercentAboveLimit / 100m) - settings.EbayOrderFee;
    }
}

/// <summary>The model of <c>_TradingCardSelling.cshtml</c>. Without ways to sell the card is too cheap to post on its own.</summary>
public sealed record TradingCardSellingModel(IReadOnlyList<TradingCardSellingWay> Ways, string SoldUrl);

/// <summary>One way to sell, what is left and what it takes.</summary>
public sealed record TradingCardSellingWay(string Name, string Amount, string Note);
