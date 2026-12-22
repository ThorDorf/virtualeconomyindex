using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Badge;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>
/// Turns a <see cref="CasePageContext"/> into the values the body prints: the headline, the drop status and the comparison
/// offers with links from <see cref="IOutboundMarketplaceLinkBuilder"/> (convention W17). Nothing is computed that the read
/// models do not hold (convention W10).
/// </summary>
public sealed class CasePageBodyBuilder(
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<CaseModel> text,
    IOptions<CasePageOptions> options)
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

        string? lastKnownText = null;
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

        var hasCurrentPrice = offers.Count > 0 && reference is not null;
        if (!hasCurrentPrice && reference is not null)
        {
            lastKnownText = text["LastKnownPrice", formatter.FormatDate(AsUtc(reference.ObservedAtUtc))].Value;
        }

        var (statusText, statusVariant) = container.Container.Status switch
        {
            ItemStatus.Active => (text["DropStatusActive"].Value, BadgeVariant.Gain),
            ItemStatus.Discontinued => (text["DropStatusDiscontinued"].Value, BadgeVariant.Neutral),
            _ => (text["DropStatusUntradable"].Value, BadgeVariant.Warning),
        };

        string? ratioText = valuation is null
            ? null
            : text["ExpectedValueRatio", formatter.FormatSharePercent(valuation.ReturnRatio * 100m), formatter.FormatPrice(valuation.OpeningCost)].Value;

        return new CasePageBodyModel(
            Context: context,
            Sections: sections,
            Heading: heading,
            ImageAlternativeText: imageAlternativeText,
            HasCurrentPrice: hasCurrentPrice,
            PriceAmount: reference?.Amount,
            PriceObservedAt: reference is null ? null : AsUtc(reference.ObservedAtUtc),
            PriceSource: reference?.MarketplaceName,
            LastKnownPriceText: lastKnownText,
            ExpectedValueAmount: valuation?.ExpectedValue,
            ExpectedValueCalculatedAt: valuation is null ? null : AsUtc(valuation.CalculatedAtUtc),
            ExpectedValueRatioText: ratioText,
            DropStatusText: statusText,
            DropStatusVariant: statusVariant,
            DataUpdatedAtUtc: dataUpdated,
            CalculatorPath: string.Format(System.Globalization.CultureInfo.InvariantCulture, options.Value.CalculatorPathFormat, container.Game.Slug, container.Container.Slug),
            Offers: offers,
            AfterFeesMethodologyPath: options.Value.AfterFeesMethodologyPath,
            ExpectedValueMethodologyPath: options.Value.ExpectedValueMethodologyPath);
    }

    private static DateTimeOffset AsUtc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
