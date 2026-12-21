using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Tabs;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary>
/// The shared part of <c>/{game}/movers/gainers/</c> and <c>/{game}/movers/losers/</c> (task WEB-032; product specification
/// section 3.9). The rows, their order and their eligibility are those of the stored snapshot.
/// </summary>
public abstract class MoversPageModelBase(
    IMoversQuery moversQuery,
    IPageIndexStateResolver indexStateResolver,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDisplayFormatter displayFormatter,
    IOptions<MoversListOptions> options,
    IStringLocalizer<MoversPageModelBase> text) : PublicPageModel
{
    /// <summary>The name of the window parameter.</summary>
    public const string WindowParameter = "window";

    public const string RankColumn = "rank";
    public const string ImageColumn = "image";
    public const string NameColumn = "name";
    public const string PriceColumn = "price";
    public const string ChangeColumn = "change";
    public const string PreviousPriceColumn = "previous-price";
    public const string LiquidityColumn = "liquidity";

    /// <summary>Which of the two lists the page shows.</summary>
    protected abstract MoversDirection Direction { get; }

    /// <summary>The list of the snapshot; set when the page is served.</summary>
    public MoversReadModel Read { get; private set; } = null!;

    /// <summary>The rows shown: at most <c>Movers:ListSize</c>.</summary>
    public IReadOnlyList<MoversRowReadModel> Rows { get; private set; } = [];

    /// <summary>The links that switch the window.</summary>
    public IReadOnlyList<TabItem> WindowTabs { get; private set; } = [];

    /// <summary>The columns of the table.</summary>
    public IReadOnlyList<ColumnDefinition> Columns { get; private set; } = [];

    public string Heading { get; private set; } = string.Empty;

    public string TableHeading { get; private set; } = string.Empty;

    public string TableCaption { get; private set; } = string.Empty;

    /// <summary>The paragraph that states the eligibility rule with the configured numbers.</summary>
    public string EligibilityText { get; private set; } = string.Empty;

    public string OppositePath { get; private set; } = string.Empty;

    public string OppositeLinkText { get; private set; } = string.Empty;

    public string GameHubPath { get; private set; } = string.Empty;

    public MoversListOptions Settings => options.Value;

    public IStringLocalizer<MoversPageModelBase> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!TryParseWindow(Request.Query, out var windowKey))
        {
            return NotFound();
        }

        var read = await moversQuery.GetAsync(gameSlug, windowKey, Direction, cancellationToken);
        if (read is null)
        {
            return NotFound();
        }

        var gainers = Direction == MoversDirection.Gainers;
        var barePath = gainers ? MoversPaths.Gainers(read.Game.Slug) : MoversPaths.Losers(read.Game.Slug);
        var windowText = text["Window." + windowKey].Value;

        Read = read;
        Rows = read.Rows.Take(options.Value.ListSize).ToList();
        GameHubPath = "/" + read.Game.Slug + "/";
        OppositePath = gainers ? MoversPaths.Losers(read.Game.Slug) : MoversPaths.Gainers(read.Game.Slug);
        OppositeLinkText = text[gainers ? "LosersLink" : "GainersLink"].Value;
        TableHeading = text[gainers ? "GainersTableHeading" : "LosersTableHeading"].Value;
        TableCaption = text[gainers ? "GainersCaption" : "LosersCaption", windowText].Value;
        WindowTabs = MoversWindowKeys.All
            .Select(key => new TabItem(
                text["Window." + key].Value,
                key == MoversWindowKeys.Hours24 ? barePath : barePath + "?" + WindowParameter + "=" + key,
                key == windowKey))
            .ToList();
        Columns =
        [
            new ColumnDefinition(RankColumn, text["RankColumn"].Value, Numeric: true),
            new ColumnDefinition(ImageColumn, text["ImageColumn"].Value, Priority: 2),
            new ColumnDefinition(NameColumn, text["NameColumn"].Value),
            new ColumnDefinition(PriceColumn, text["PriceColumn"].Value, Numeric: true),
            new ColumnDefinition(ChangeColumn, text["ChangeColumn", windowText].Value, Numeric: true),
            new ColumnDefinition(PreviousPriceColumn, text["PreviousPriceColumn"].Value, Numeric: true, Priority: 2),
            new ColumnDefinition(LiquidityColumn, text["LiquidityColumn"].Value, Numeric: true, Priority: 3),
        ];
        EligibilityText = string.Format(
            CultureInfo.InvariantCulture,
            text["EligibilityFormat"].Value,
            displayFormatter.FormatPrice(options.Value.MinimumPrice),
            options.Value.MinimumMarketplaces,
            options.Value.MinimumLiquidityScore);

        // The read model has no short name of the game; its slug in capitals is the tag of the title patterns ("CS2").
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["gameTag"] = read.Game.Slug.ToUpperInvariant(),
            ["direction"] = text[gainers ? "DirectionGainers" : "DirectionLosers"].Value,
            ["directionLowerCase"] = text[gainers ? "DirectionLowerCaseGainers" : "DirectionLowerCaseLosers"].Value,
            ["movement"] = text[gainers ? "MovementRose" : "MovementFell"].Value,
        };
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.Movers, values);

        this.SetPageType(WebPageTypes.Movers);
        this.SetGame(read.Game.Slug, read.Game.Identifier);
        Metadata.CacheTags.Add(CacheTags.Catalogue(read.Game.Identifier));
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.Movers, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(PagePatternType.Movers, values);
        Metadata.CanonicalPath = barePath;
        Metadata.IndexState = await indexStateResolver.ResolveAsync(barePath, cancellationToken);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(read.Game.Name, GameHubPath),
            new BreadcrumbEntry(text[gainers ? "BreadcrumbGainers" : "BreadcrumbLosers"].Value, null),
        ];
        Metadata.ContentModifiedAtUtc = read.CalculatedAtUtc;
        var entries = Rows.Select(row => new ItemListEntry(NameOf(row), PathOf(row))).ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, Heading, entries.Count, entries))
        {
            Metadata.StructuredData.Add(node);
        }

        return Page();
    }

    /// <summary>The name of the variant: the item name, followed by the variant label when there is one.</summary>
    public string NameOf(MoversRowReadModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.VariantLabel.Length == 0 ? row.ItemName : text["VariantNameFormat", row.ItemName, row.VariantLabel].Value;
    }

    public string PathOf(MoversRowReadModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return MoversPaths.Variant(Read.Game.Slug, row.ItemSlug, row.VariantSlug);
    }

    /// <summary>
    /// No parameter is the 24 hour window. <c>24-hours</c> itself is refused, so that one URL exists per view, and so is
    /// any other value or a repeated parameter.
    /// </summary>
    private static bool TryParseWindow(IQueryCollection query, out string windowKey)
    {
        windowKey = MoversWindowKeys.Hours24;
        if (!query.TryGetValue(WindowParameter, out var values))
        {
            return true;
        }

        if (values.Count != 1 || values[0] is not (MoversWindowKeys.Days7 or MoversWindowKeys.Days30))
        {
            return false;
        }

        windowKey = values[0]!;
        return true;
    }
}
