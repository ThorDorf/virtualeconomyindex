using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Pages.Containers.History;

/// <summary>
/// "Data summary" of the case (task WEB-029 step 4): the sentences of the case families. A fact the page does not know stays
/// null, and the sentence that needs it is not written.
/// </summary>
public sealed class CaseSummarySection(
    IDataSummaryBuilder<CaseSummaryFacts> builder,
    IOptions<CasePageOptions> options,
    IStringLocalizer<CaseSummarySection> text) : IPageSection<CasePageContext>
{
    public int Order => 1390;

    public string PartialPath => "~/Pages/Items/Related/_DataSummary.cshtml";

    public ValueTask<object?> BuildModelAsync(CasePageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var summary = builder.Build(
            context.Container.Container.ItemIdentifier,
            BuildFacts(context),
            options.Value.SummaryMinimumSentences,
            options.Value.SummaryMaximumSentences);

        return ValueTask.FromResult<object?>(summary.MeetsMinimum ? new DataSummaryModel(text["Heading"].Value, summary.Sentences) : null);
    }

    private static CaseSummaryFacts BuildFacts(CasePageContext context)
    {
        var page = context.Container;
        var asks = (context.Comparison?.Rows ?? [])
            .Where(row => row.Freshness == PriceFreshness.Current)
            .OrderBy(row => row.ListedAsk.Amount)
            .ToList();

        // The drop pool is left out: the catalogue stores every item as active and does not know which cases still drop.
        // The expected value is left out: its sentence states the return before the key cost, which reads as a profit where
        // there is none. The opening of the page and "Expected value" name it next to the full cost (decision POS-5).
        // Without a current listing the price is only the last known one, and no sentence may call it today's.
        var price = asks.Count == 0 ? null : page.ReferencePrice?.Amount;
        return new CaseSummaryFacts(
            CaseName: page.Container.Name,
            CasePrice: price,
            ThirtyDayChangePercent: context.ChangePercent30Days,
            MarketplaceCount: asks.Count,
            CheapestMarketplaceName: asks.FirstOrDefault()?.MarketplaceName,
            LowestPrice: asks.FirstOrDefault()?.ListedAsk.Amount,
            HighestPrice: asks.LastOrDefault()?.ListedAsk.Amount);
    }
}
