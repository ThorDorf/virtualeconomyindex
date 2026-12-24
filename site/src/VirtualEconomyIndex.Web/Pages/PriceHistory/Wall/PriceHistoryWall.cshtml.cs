using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Wall;

/// <summary><c>/{game}/price-history/</c>: every item against the bond over the same time, best first.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class PriceHistoryWallModel(
    PriceHistoryReader reader,
    IOptions<PriceHistoryOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<PriceHistoryTexts> text) : PublicPageModel
{
    public string GameSlug { get; private set; } = string.Empty;

    public PriceHistorySnapshot Snapshot { get; private set; } = null!;

    public PriceHistoryPeriod Period { get; private set; } = PriceHistoryPeriod.All[^1];

    /// <summary>The week the comparison starts in.</summary>
    public int FirstWeek { get; private set; }

    /// <summary>The items that rose more than the bond, with what became of their price in bonds, best first.</summary>
    public IReadOnlyList<(PriceHistoryItem Item, double Factor)> Ahead { get; private set; } = [];

    /// <summary>The items that did not.</summary>
    public IReadOnlyList<(PriceHistoryItem Item, double Factor)> Behind { get; private set; } = [];

    /// <summary>The groups of items, with the picture of the most expensive item and the change of their prices in coins.</summary>
    public IReadOnlyList<(string Slug, string Name, string? PictureKey, double Factor)> Groups { get; private set; } = [];

    public double BondFactor { get; private set; }

    public int Tint { get; private set; }

    public string SourceUrl { get; private set; } = string.Empty;

    public IStringLocalizer<PriceHistoryTexts> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, [FromQuery(Name = PriceHistoryPeriod.QueryName)] string? period, CancellationToken cancellationToken)
    {
        if (await reader.ReadAsync(gameSlug, cancellationToken) is not { } snapshot)
        {
            return NotFound();
        }

        var settings = options.Value.Games[gameSlug];
        (Snapshot, GameSlug, Tint, SourceUrl, Period) = (snapshot, gameSlug, settings.Tint, settings.SourceUrl, PriceHistoryPeriod.Of(period));
        var bond = snapshot.Bond.Prices;
        FirstWeek = Period.FirstWeek(bond.FirstWeek, bond.LastWeek) ?? bond.FirstWeek;
        BondFactor = bond.Factor(FirstWeek, bond.LastWeek)!.Value;
        var results = snapshot.Items
            .Where(item => item.Prices.Has(FirstWeek))
            .Select(item => (Item: item, Factor: item.Prices.Factor(FirstWeek, bond.LastWeek)!.Value / BondFactor))
            .OrderByDescending(result => result.Factor)
            .ToList();
        Ahead = [.. results.Where(result => result.Factor > 1)];
        Behind = [.. results.Where(result => result.Factor <= 1)];
        Groups = [.. settings.Groups.Select(group => group.Slug).Prepend(PriceHistoryPaths.AllItems)
            .Where(slug => snapshot.Groups.TryGetValue(slug, out var series) && series.Has(FirstWeek))
            .Select(slug => (slug, text["Group." + slug].Value, PictureOf(slug), snapshot.Groups[slug].Factor(FirstWeek, bond.LastWeek)!.Value))];

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, snapshot.GameIdentifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Wall.PageTitle"].Value);
        Metadata.Description = text["Wall.PageDescription", snapshot.Items.Count].Value;
        Metadata.CanonicalPath = PriceHistoryPaths.Wall(gameSlug);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = snapshot.UpdatedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(snapshot.GameName, $"/{gameSlug}/"),
            new BreadcrumbEntry(text["LinkText"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(text["Wall.ShareCardTitle"].Value, Ahead.Concat(Behind).Select(result => ShareCardTiles.Moved(result.Item.PictureKey, (decimal)(result.Factor - 1) * 100m)));
        return Page();
    }

    private string? PictureOf(string groupSlug) => Snapshot.Items
        .Where(item => item.PictureKey is not null && (groupSlug == PriceHistoryPaths.AllItems || item.GroupSlug == groupSlug))
        .MaxBy(item => item.Prices.Last)?.PictureKey;

    public string AddressOf(PriceHistoryPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        return PriceHistoryPaths.Wall(GameSlug) + (period.Slug.Length == 0 ? string.Empty : $"?{PriceHistoryPeriod.QueryName}={period.Slug}");
    }
}
