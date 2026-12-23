using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.VariantSelector;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Pages.Items.Provenance;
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
    string? LongNumberClass,
    DateTimeOffset? HeadlineObservedAt,
    string? HeadlineSource,
    string? LastKnownPriceText,
    string? OfferText,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    string? CheapestMarketplaceName,
    decimal? CheapestPrice,
    DateTimeOffset? CheapestObservedAt,
    bool IsLowConfidence,
    DateTime? DataUpdatedAtUtc,
    OutboundMarketplaceLink? CheapestLink,
    OutboundMarketplaceLink? EbayLink,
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
    ItemColour? Colour = null,
    WearRangeModel? WearRange = null)
{
    private const string Bar = " | ";

    /// <summary>False when the item has no picture address: the stage then shows no empty frame.</summary>
    public bool HasPicture => !string.IsNullOrWhiteSpace(Context.Item.Item.ImageSourceUrl);

    /// <summary>What the star puts on the watchlist: the shown version, or the item while its default version is shown.</summary>
    public string WatchPath => IsDefaultShown || ShownVariantUrl is null
        ? ItemPageBodyBuilder.ItemPath(Context.Item.Game.Slug, Context.Item.Item.Slug)
        : ShownVariantUrl;

    /// <summary>The address of the default version while it is shown: a card of that version may have put it on the watchlist.</summary>
    public string? WatchAlias => IsDefaultShown ? ShownVariantUrl : null;

    private bool IsDefaultShown => Context.SelectedVariant?.Identifier == Context.Item.DefaultVariantIdentifier;

    /// <summary>The part of the heading before its first bar ("AK-47"), without the star of a knife or glove, or null when it has none.</summary>
    public string? HeadingKind => Heading.IndexOf(Bar, StringComparison.Ordinal) is > 0 and var bar ? Heading[..bar].TrimStart('★', ' ') : null;

    /// <summary>The rest of the heading ("Redline").</summary>
    public string HeadingName => HeadingKind is null ? Heading.TrimStart('★', ' ') : Heading[(Heading.IndexOf(Bar, StringComparison.Ordinal) + Bar.Length)..];
}
