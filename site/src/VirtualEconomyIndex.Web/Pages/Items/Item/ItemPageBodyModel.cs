using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.VariantSelector;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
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
    int? SavingPercent,
    DateTimeOffset? CheapestObservedAt,
    bool IsLowConfidence,
    DateTime? DataUpdatedAtUtc,
    OutboundMarketplaceLink? CheapestLink,
    OutboundMarketplaceLink? EbayLink,
    IReadOnlyList<VariantCell> VariantCells,
    string? CurrentVariantUrl,
    string? ShownVariantUrl,
    string? ShownVariantLabel,
    string? PriceSourceUrl,
    int? SeasonDay,
    IReadOnlyList<MarketplaceOffer> Offers,
    bool HasMarketplaceComparison,
    string AfterFeesMethodologyPath,
    string Tint,
    StageNumberFormat HistoryFormat,
    IReadOnlyList<ChartPoint> History,
    IReadOnlyList<ChoiceItem> Ranges,
    IReadOnlyList<ItemVersionCell> VersionCells,
    bool IsNameFirst = false,
    TradingCardContent? Card = null,
    ItemColour? Colour = null,
    WearRangeModel? WearRange = null)
{
    private const string Bar = " | ";

    /// <summary>False when there is no picture of the item: the stage then shows no empty frame.</summary>
    public required bool HasPicture { get; init; }

    /// <summary>The last 24 hours while the page shows them, else null.</summary>
    public LastDayPrices? LastDay { get; init; }

    /// <summary>The page with every chart of the shown version, or null while there is neither a line nor anything to compare.</summary>
    public string? AnalyticsPath =>
        PeriodChange.IsLine(History) || (HeadlineAmount is not null && (Context.Comparison?.Rows.Count > 1 || Context.Item.Variants.Count(variant => variant.ReferencePrice is not null) > 1))
            ? ItemPageBodyBuilder.AnalyticsPath(Context)
            : null;

    /// <summary>What the star puts on the watchlist: the shown version, or the item while its default version is shown.</summary>
    public string WatchPath => IsDefaultShown || ShownVariantUrl is null
        ? ItemPageBodyBuilder.ItemPath(Context.Item.Game.Slug, Context.Item.Item.Slug)
        : ShownVariantUrl;

    /// <summary>The address of the default version while it is shown: a card of that version may have put it on the watchlist.</summary>
    public string? WatchAlias => IsDefaultShown ? ShownVariantUrl : null;

    private bool IsDefaultShown => Context.SelectedVariant?.Identifier == Context.Item.DefaultVariantIdentifier;

    /// <summary>The part of the heading before its first bar ("AK-47"), without the star of a knife or glove, or null when it has none.</summary>
    public string? HeadingKind => KindOf(Heading);

    /// <summary>The rest of the heading ("Redline").</summary>
    public string HeadingName => NameOf(Heading);

    /// <summary>"AK-47" of "AK-47 | Redline", or null for a name without a bar.</summary>
    public static string? KindOf(string name) => name.IndexOf(Bar, StringComparison.Ordinal) is > 0 and var bar ? name[..bar].TrimStart('★', ' ') : null;

    /// <summary>"Redline" of "AK-47 | Redline".</summary>
    public static string NameOf(string name) => KindOf(name) is null ? name.TrimStart('★', ' ') : name[(name.IndexOf(Bar, StringComparison.Ordinal) + Bar.Length)..];
}

/// <summary>One version of the item with its price, such as a wear, a quality or the finish of a card.</summary>
/// <param name="Text">The name of the version.</param>
/// <param name="PriceText">Its price, or null when it has none.</param>
/// <param name="Url">The page that shows it.</param>
/// <param name="IsCurrent">True for the version the page shows.</param>
public sealed record ItemVersionCell(string Text, string? PriceText, string Url, bool IsCurrent);

/// <summary>One step of the row of neighbours by price: the item itself and those around it, from cheap to expensive.</summary>
public sealed record ItemShelfEntry(string? Kind, string Name, string Url, string? ImageKey, string? PriceText, bool IsCurrent, TradingCardContent? Card = null);
