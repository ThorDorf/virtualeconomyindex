using VirtualEconomyIndex.Web.Pages.Games.Hub;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.Item;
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

    /// <summary>Which of the two lists the page shows.</summary>
    protected abstract MoversDirection Direction { get; }

    /// <summary>The list of the snapshot; set when the page is served.</summary>
    public MoversReadModel Read { get; private set; } = null!;

    /// <summary>The rows shown: at most <c>Movers:ListSize</c>.</summary>
    public IReadOnlyList<MoversRowReadModel> Rows { get; private set; } = [];

    /// <summary>The largest move of the window, at the top of the page; null without one.</summary>
    public GameHubItem? Largest { get; private set; }

    /// <summary>The change of <see cref="Largest"/>.</summary>
    public string LargestChangeText { get; private set; } = string.Empty;

    /// <summary>The moves after the largest one.</summary>
    public IReadOnlyList<GameHubItem> Others { get; private set; } = [];

    /// <summary>The links that switch the window.</summary>
    public IReadOnlyList<ChoiceItem> WindowChoices { get; private set; } = [];

    public string Heading { get; private set; } = string.Empty;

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

        // A window without a row shows the shortest other one that has some, and is not offered as a choice.
        var emptyWindows = new List<string>();
        foreach (var other in MoversWindowKeys.All.Where(key => key != windowKey))
        {
            if (read.Rows.Count > 0)
            {
                break;
            }

            emptyWindows.Add(windowKey);
            windowKey = other;
            read = await moversQuery.GetAsync(gameSlug, other, Direction, cancellationToken) ?? read;
        }

        var gainers = Direction == MoversDirection.Gainers;
        var barePath = gainers ? MoversPaths.Gainers(read.Game.Slug) : MoversPaths.Losers(read.Game.Slug);

        Read = read;
        Rows = read.Rows.Take(options.Value.ListSize).ToList();
        GameHubPath = "/" + read.Game.Slug + "/";
        OppositePath = gainers ? MoversPaths.Losers(read.Game.Slug) : MoversPaths.Gainers(read.Game.Slug);
        OppositeLinkText = text[gainers ? "LosersLink" : "GainersLink"].Value;
        WindowChoices = Rows.Count == 0 ? [] : MoversWindowKeys.All
            .Where(key => !emptyWindows.Contains(key))
            .Select(key => new ChoiceItem(
                text["WindowShort." + key].Value,
                key == MoversWindowKeys.Hours24 ? barePath : barePath + "?" + WindowParameter + "=" + key,
                key == windowKey))
            .ToList();

        var currencyCode = read.Game.NativeCurrencyCode;
        var rules = options.Value.RulesOf(read.Game.Slug);
        var minimumPrice = displayFormatter.FormatPrice(rules.MinimumPrice, currencyCode);
        EligibilityText = rules is { MinimumTradedDays: { } tradedDays, MinimumDailyTradedValue: { } dailyValue }
            ? text["EligibilityTradedFormat", tradedDays, displayFormatter.FormatMarketValue(dailyValue, currencyCode), minimumPrice].Value
            : rules.MinimumTradedDays is { } daysWithTrades
            ? text["EligibilityTradedDaysFormat", minimumPrice, daysWithTrades].Value
            : rules is { MinimumDailyTradedValue: { } tradedValue, SteadyPrices: not null }
            ? text["EligibilityOfSteadyExchangeFormat", minimumPrice, displayFormatter.FormatPrice(tradedValue, currencyCode)].Value
            : rules is { MinimumMarketplaces: 1, MinimumLiquidityScore: 0 }
            ? text["EligibilityPriceFormat", minimumPrice].Value
            : rules.MinimumMarketplaces == 1
            ? text["EligibilityOfExchangeFormat", minimumPrice, rules.MinimumLiquidityScore].Value
            : text.ForGame("EligibilityFormat", read.Game.ShortName, minimumPrice, rules.MinimumMarketplaces, rules.MinimumLiquidityScore);

        if (rules is { MinimumTradedDays: not null, MinimumLiquidityScore: > 0 })
        {
            EligibilityText += " " + text["EligibilityLiquidityFormat", rules.MinimumLiquidityScore].Value;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["gameTag"] = read.Game.ShortName,
            ["direction"] = text[gainers ? "DirectionGainers" : "DirectionLosers"].Value,
            ["directionLowerCase"] = text[gainers ? "DirectionLowerCaseGainers" : "DirectionLowerCaseLosers"].Value,
            ["movement"] = text[gainers ? "MovementRose" : "MovementFell"].Value,
        };
        Heading = pagePatternBuilder.BuildHeading(PagePatternType.Movers, values);

        var items = Rows.Select(row => ItemOf(row, currencyCode)).ToList();
        Largest = items.FirstOrDefault();
        LargestChangeText = Largest is null ? string.Empty : displayFormatter.FormatChangePercent(Rows[0].ChangePercent);
        Others = [.. items.Skip(1)];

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
        var entries = Rows.Select(row => new ItemListEntry(NameOf(row), row.ContainerUrlPath ?? ItemPageBodyBuilder.ItemPath(read.Game.Slug, row.ItemSlug))).ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, Heading, entries.Count, entries))
        {
            Metadata.StructuredData.Add(node);
        }

        Metadata.OpenGraph.Card = new PageShareCard(Heading, Rows.Select(row => ShareCardTiles.Moved(row.ImageSourceUrl, row.ChangePercent)));
        return Page();
    }

    private GameHubItem ItemOf(MoversRowReadModel row, string? currencyCode) => new(
        GameHubItemReader.ShortName(row.ItemName),
        VariantLabels.Telling(row.VariantLabel),
        PathOf(row),
        string.IsNullOrWhiteSpace(row.ImageSourceUrl) ? null : row.ImageSourceUrl,
        displayFormatter.FormatShortPrice(row.Price.Amount, currencyCode),
        row.ChangePercent)
    { CardPriceText = displayFormatter.FormatCardPrice(row.Price.Amount, currencyCode) };

    /// <summary>The name of the variant: the item name, followed by the variant label when there is one.</summary>
    public string NameOf(MoversRowReadModel row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return VariantLabels.Shown(row.VariantLabel) is { } label ? text["VariantNameFormat", row.ItemName, label].Value : row.ItemName;
    }

    public string PathOf(MoversRowReadModel row) => MoversPaths.Mover(Read.Game.Slug, row, Read.WindowKey);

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
