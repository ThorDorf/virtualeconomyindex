using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>
/// Turns a <see cref="CasePageContext"/> into the values the body prints: the stage and the comparison offers
/// with links from <see cref="IOutboundMarketplaceLinkBuilder"/> (convention W17). Nothing is computed that the read
/// models do not hold (convention W10).
/// </summary>
public sealed class CasePageBodyBuilder(
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<CaseModel> text,
    IOptions<CasePageOptions> options,
    IItemPictureColour pictureColour)
{
    /// <summary>The path of the case page.</summary>
    public static string CasePath(string gameSlug, string containerSlug) => "/" + gameSlug + "/cases/" + containerSlug + "/";

    public CasePageBodyModel Build(
        CasePageContext context,
        IReadOnlyList<RenderedPageSection> sections,
        string heading,
        string imageAlternativeText)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(sections);

        var container = context.Container;
        var reference = container.ReferencePrice;
        var valuation = container.Valuation;

        DateTime? dataUpdated = new[] { reference?.ObservedAtUtc, valuation?.CalculatedAtUtc }.Max();

        var offers = new List<MarketplaceOffer>();
        foreach (var row in context.Comparison?.Rows ?? [])
        {
            var link = linkBuilder.Build(row.MarketplaceSlug, container.Container.Slug, context.VariantSlug, AffiliatePlacement.ComparisonTable);
            offers.Add(new MarketplaceOffer(
                Name: row.MarketplaceName,
                // Marketplace profile pages are not built yet; the name stays plain text until they are (convention W3).
                ProfileUrl: null,
                LogoUrl: null,
                LowestAsk: row.ListedAsk.Amount,
                HighestBid: row.HighestBuyOrderPrice?.Amount,
                TotalBuyerPrice: row.TotalBuyerPrice?.Amount,
                Listings: row.Quantity,
                ObservedAt: AsUtc(row.ListedAsk.ObservedAtUtc),
                OutboundUrl: link.Url,
                IsAffiliate: link.IsAffiliate,
                IsSponsored: false));
        }

        var cheapest = offers.Count > 0 ? context.Comparison!.Rows[0] : null;
        return new CasePageBodyModel(
            Context: context,
            Sections: sections,
            Stage: BuildStage(context, sections, heading, imageAlternativeText, hasCurrentPrice: offers.Count > 0 && reference is not null),
            CheapestOffer: offers.FirstOrDefault(),
            CheapestLink: cheapest is null
                ? null
                : linkBuilder.Build(cheapest.MarketplaceSlug, container.Container.Slug, context.VariantSlug, AffiliatePlacement.ItemSummary),
            DataUpdatedAtUtc: dataUpdated,
            Offers: offers,
            AfterFeesMethodologyPath: options.Value.AfterFeesMethodologyPath);
    }

    private StageContent BuildStage(
        CasePageContext context,
        IReadOnlyList<RenderedPageSection> sections,
        string heading,
        string imageAlternativeText,
        bool hasCurrentPrice)
    {
        var container = context.Container;
        var reference = container.ReferencePrice;
        var history = sections.Select(section => section.Model).OfType<PriceHistoryModel>().FirstOrDefault();
        var hasLine = history is { Series.Count: >= SvgChartRenderer.MinimumPoints };
        var note = reference is null
            ? text["NoPrice"].Value
            : hasCurrentPrice ? text["PriceBasis"].Value : text["LastKnownPrice", formatter.FormatDate(AsUtc(reference.ObservedAtUtc))].Value;

        return new StageContent(
            Name: heading,
            Lead: BuildLead(container),
            ImageKey: container.Container.ImageSourceUrl,
            ImageAlternativeText: imageAlternativeText,
            Tint: pictureColour.GetHueStep(container.Container.ImageSourceUrl),
            Number: reference is null ? null : formatter.FormatPrice(reference.Amount),
            ChangePercent: hasCurrentPrice && !hasLine ? context.ChangePercent24Hours : null,
            ChangeWindow: text["Window24Hours"].Value,
            Note: note,
            UpdatedAt: hasCurrentPrice ? AsUtc(reference!.ObservedAtUtc) : null,
            Points: hasLine ? history!.Series : null,
            PointFormat: StageNumberFormat.Dollars,
            // Another range than the default always shows the choice, so that there is a way back.
            Choices: hasLine || context.Range != ChartRangeLinks.Default ? BuildRanges(context) : null,
            ChoicesLabel: text["RangeLabel"].Value,
            Identifier: "chart",
            Trail:
            [
                new BreadcrumbItem(text["BreadcrumbHome"].Value, "/"),
                new BreadcrumbItem(container.Game.Name, "/" + container.Game.Slug + "/"),
                new BreadcrumbItem(text["BreadcrumbCases"].Value, "/" + container.Game.Slug + "/cases/"),
                new BreadcrumbItem(container.Container.Name, null),
            ]);
    }

    /// <summary>
    /// What is inside on average next to what opening costs. Facts only (decision POS-5). An active case says nothing about
    /// the drop pool: the catalogue stores every item as active, so it does not know which cases still drop.
    /// </summary>
    private string? BuildLead(ContainerPageReadModel container)
    {
        var sentences = new[]
        {
            container.Valuation is { } valuation
                ? text["LeadValue", formatter.FormatPrice(valuation.ExpectedValue), formatter.FormatPrice(valuation.OpeningCost)].Value
                : null,
            container.Container.Status switch
            {
                ItemStatus.Discontinued => text["DropStatusDiscontinued"].Value,
                ItemStatus.Untradable => text["DropStatusUntradable"].Value,
                _ => null,
            },
        };
        var lead = string.Join(' ', sentences.OfType<string>());
        return lead.Length == 0 ? null : lead;
    }

    /// <summary>The open ranges as plain links to the same page; the default range is the bare address.</summary>
    private List<ChoiceItem> BuildRanges(CasePageContext context)
    {
        var path = CasePath(context.Container.Game.Slug, context.Container.Container.Slug);
        return new[] { ChartRange.SevenDays, ChartRange.ThirtyDays, ChartRange.NinetyDays }
            .Select(range => new ChoiceItem(
                text["Range" + range].Value,
                range == ChartRangeLinks.Default ? path : path + "?" + ChartRangeLinks.RangeParameter + "=" + ChartRangeLinks.Value(range),
                range == context.Range))
            .ToList();
    }

    private static DateTimeOffset AsUtc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
