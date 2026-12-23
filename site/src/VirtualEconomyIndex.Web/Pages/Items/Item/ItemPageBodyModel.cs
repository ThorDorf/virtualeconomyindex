using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.VariantSelector;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>The model of <c>_ItemPageBody.cshtml</c>, shared by the item page and the variant page.</summary>
public sealed record ItemPageBodyModel(
    ItemPageContext Context,
    IReadOnlyList<RenderedPageSection> Sections,
    string Heading,
    string ImageAlternativeText,
    RarityGrade? Rarity,
    bool HasCurrentPrice,
    decimal? HeadlineAmount,
    DateTimeOffset? HeadlineObservedAt,
    string? HeadlineSource,
    string? LastKnownPriceText,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    string? CheapestMarketplaceName,
    decimal? CheapestPrice,
    DateTimeOffset? CheapestObservedAt,
    bool IsLowConfidence,
    DateTime? DataUpdatedAtUtc,
    OutboundMarketplaceLink? CheapestLink,
    IReadOnlyList<VariantCell> VariantCells,
    string? CurrentVariantUrl,
    string? ShownVariantUrl,
    string? ShownVariantLabel,
    ChoiceItem? PriceListLink,
    string? PriceSourceUrl,
    int? SeasonDay,
    IReadOnlyList<MarketplaceOffer> Offers,
    bool HasMarketplaceComparison,
    string AfterFeesMethodologyPath,
    string Tint,
    StageNumberFormat HistoryFormat,
    IReadOnlyList<ChartPoint> History,
    IReadOnlyList<ChoiceItem> Ranges,
    IReadOnlyList<ChoiceItem> Qualities,
    IReadOnlyList<ChoiceItem> Exteriors,
    IReadOnlyList<ChoiceItem> Versions,
    bool IsNameFirst = false,
    TradingCardContent? Card = null,
    ItemColour? Colour = null)
{
    private const string Bar = " | ";

    /// <summary>False when the item has no picture address: the stage then shows no empty frame.</summary>
    public bool HasPicture => !string.IsNullOrWhiteSpace(Context.Item.Item.ImageSourceUrl);

    /// <summary>The part of the heading before its first bar ("AK-47"), without the star of a knife or glove, or null when it has none.</summary>
    public string? HeadingKind => Heading.IndexOf(Bar, StringComparison.Ordinal) is > 0 and var bar ? Heading[..bar].TrimStart('★', ' ') : null;

    /// <summary>The rest of the heading ("Redline").</summary>
    public string HeadingName => HeadingKind is null ? Heading.TrimStart('★', ' ') : Heading[(Heading.IndexOf(Bar, StringComparison.Ordinal) + Bar.Length)..];
}
