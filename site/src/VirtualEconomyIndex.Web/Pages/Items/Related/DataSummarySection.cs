using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>
/// "Data summary" (task WEB-023 step 2): the sentences of the item families for the selected variant. A fact the page does
/// not know stays null, and the sentence that needs it is not written.
/// </summary>
public sealed class DataSummarySection(
    IDataSummaryBuilder<ItemSummaryFacts> builder,
    IOptions<ItemsRelatedOptions> options,
    IDisplayFormatter formatter,
    IStringLocalizer<DataSummarySection> text) : IPageSection<ItemPageContext>
{
    /// <summary>At the end of the page, above the line on the method: the page itself shows these facts as pictures.</summary>
    public int Order => 1390;

    public string PartialPath => "~/Pages/Items/Related/_DataSummary.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The sentences are written in dollars, which a game with its own currency never shows (URL-3).
        if (context.SelectedVariant is not { } variant || !formatter.PricesAreConvertible)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var settings = options.Value;
        var summary = builder.Build(
            context.IsVariantPage ? variant.Identifier : context.Item.Item.Identifier,
            BuildFacts(context, variant),
            settings.MinimumSentences,
            context.IsVariantPage ? settings.VariantMaximumSentences : settings.ItemMaximumSentences);

        return ValueTask.FromResult<object?>(summary.MeetsMinimum ? new DataSummaryModel(text["Heading"].Value, summary.Sentences) : null);
    }

    private static ItemSummaryFacts BuildFacts(ItemPageContext context, ItemPageVariantReadModel variant)
    {
        var item = context.Item;

        // Without a current listing the reference price is only the last known one, and no sentence may call it today's.
        var currentPrice = variant.LowestPrice is null ? null : variant.ReferencePrice?.Amount;

        // Only current listings (PROD-5), and only when the page headline names the same marketplace as the cheapest: a
        // lower ask that the reference price rejects as an outlier must not contradict it.
        var asks = (context.Comparison?.Rows ?? [])
            .Where(row => row.Freshness == PriceFreshness.Current)
            .OrderBy(row => row.ListedAsk.Amount)
            .ToList();
        if (asks.Count == 0 || asks[0].MarketplaceSlug != variant.LowestPrice?.MarketplaceSlug)
        {
            asks = [];
        }

        return new ItemSummaryFacts(
            ItemName: item.Variants.Count > 1 ? $"{item.Item.Name} ({variant.Label})" : item.Item.Name,
            CurrentPrice: currentPrice,
            PriceThirtyDaysAgo: PriceBefore(currentPrice, variant.ChangePercent30Days),
            ThirtyDayChangePercent: variant.ChangePercent30Days,
            MarketplaceCount: asks.Count,
            CheapestMarketplaceName: asks.FirstOrDefault()?.MarketplaceName,
            LowestPrice: asks.FirstOrDefault()?.ListedAsk.Amount,
            DearestMarketplaceName: asks.LastOrDefault()?.MarketplaceName,
            HighestPrice: asks.LastOrDefault()?.ListedAsk.Amount,
            HistoryDays: variant.HistoryDays,
            HistoryLowPrice: variant.HistoryLowPrice,
            HistoryHighPrice: variant.HistoryHighPrice);
    }

    /// <summary>The price the stored change was calculated from; null for a fall of 100 percent, which has no such price.</summary>
    private static decimal? PriceBefore(decimal? price, decimal? changePercent) =>
        price is { } now && changePercent is { } change && change > -100m ? now / (1m + (change / 100m)) : null;
}
