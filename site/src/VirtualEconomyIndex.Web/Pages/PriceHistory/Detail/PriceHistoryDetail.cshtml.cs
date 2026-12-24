using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Detail;

/// <summary><c>/{game}/price-history/{slug}/</c>: the years of one item, or of a group of items, counted in coins or in bonds.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]
public sealed class PriceHistoryDetailModel(
    PriceHistoryReader reader,
    IOptions<PriceHistoryOptions> options,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IItemPictureColour pictureColour,
    IStringLocalizer<PriceHistoryTexts> text) : PublicPageModel
{
    public const string UnitQueryName = "in";
    public const string BondsUnit = "bonds";

    /// <summary>A smaller weekly change would be printed as 0.</summary>
    private const double SmallestSwing = 0.05;

    public string GameSlug { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    /// <summary>The state of the item that its name ends with, such as "uncharged".</summary>
    public string? State { get; private set; }

    /// <summary>The item; null on the page of a group.</summary>
    public PriceHistoryItem? Item { get; private set; }

    /// <summary>The pictures at the top: that of the item, or the most expensive of the group.</summary>
    public IReadOnlyList<PriceHistoryItem> Pictures { get; private set; } = [];

    public int? Tint { get; private set; }

    /// <summary>The colour of all items together.</summary>
    public int GroupTint { get; private set; }

    /// <summary>The prices in coins, or the course of the group.</summary>
    public PriceSeries Series { get; private set; } = null!;

    /// <summary>What the page is counted in: <see cref="Series"/> itself, or that in bonds.</summary>
    public PriceSeries Shown { get; private set; } = null!;

    public PriceSeries Bonds { get; private set; } = null!;

    public bool IsInBonds { get; private set; }

    /// <summary>False for the bond itself.</summary>
    public bool CanBeInBonds { get; private set; }

    public PriceHistoryPeriod Period { get; private set; } = PriceHistoryPeriod.All[^1];

    /// <summary>The periods the history covers.</summary>
    public IReadOnlyList<PriceHistoryPeriod> Periods { get; private set; } = [];

    public int FirstWeek { get; private set; }

    public PriceHistorySnapshot Snapshot { get; private set; } = null!;

    public IReadOnlyList<UpdateEffect> Updates { get; private set; } = [];

    public IReadOnlyList<PriceCompanion> Companions { get; private set; } = [];

    /// <summary>The calmest item, this one and the wildest.</summary>
    public IReadOnlyList<PriceHistoryItem> Swings { get; private set; } = [];

    /// <summary>The items to go on with: those of the same group.</summary>
    public IReadOnlyList<PriceHistoryItem> Others { get; private set; } = [];

    public string? OthersSlug { get; private set; }

    public string SourceUrl { get; private set; } = string.Empty;

    public int UpdateEffectWeeks { get; private set; }

    public IStringLocalizer<PriceHistoryTexts> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string slug, [FromQuery(Name = PriceHistoryPeriod.QueryName)] string? period, [FromQuery(Name = UnitQueryName)] string? unit, CancellationToken cancellationToken)
    {
        if (await reader.ReadAsync(gameSlug, cancellationToken) is not { } snapshot)
        {
            return NotFound();
        }

        var settings = options.Value.Games[gameSlug];
        (Snapshot, GameSlug, Slug, SourceUrl, UpdateEffectWeeks, GroupTint) = (snapshot, gameSlug, slug, settings.SourceUrl, settings.UpdateEffectWeeks, settings.Tint);
        Item = snapshot.Items.Prepend(snapshot.Bond).FirstOrDefault(item => item.Slug == slug);
        if (Item is not null)
        {
            (Name, State) = Item.SplitName();
            Series = Item.Prices;
            Pictures = [Item];
            Tint = pictureColour.GetHueStep(Item.PictureKey, gameSlug);
            Companions = PriceHistoryCalculator.Companions(Item, snapshot.Items, settings);
            var bySwing = snapshot.Items.Append(Item).DistinctBy(item => item.Slug).Where(item => item.Swing >= SmallestSwing).OrderBy(item => item.Swing).ToList();
            Swings = [.. new[] { bySwing[0], Item, bySwing[^1] }.DistinctBy(item => item.Slug)];
            OthersSlug = Item.GroupSlug;
            Others =
            [
                .. snapshot.Items
                    .Where(item => item != Item && (Item.GroupSlug is null || item.GroupSlug == Item.GroupSlug))
                    .OrderByDescending(item => item.Prices.Last * item.DailyTrades)
                    .Take(settings.OtherItemCount),
            ];
        }
        else if (snapshot.Groups.TryGetValue(slug, out var series))
        {
            Name = text["Group." + slug].Value;
            Series = series;
            Tint = settings.Tint;
            Others = [.. snapshot.Items.Where(item => slug == PriceHistoryPaths.AllItems || item.GroupSlug == slug)];
            Pictures = [.. Others.Where(item => item.PictureKey is not null).OrderByDescending(item => item.Prices.Last).Take(3)];
        }
        else
        {
            return NotFound();
        }

        Bonds = Series.In(snapshot.Bond.Prices);
        CanBeInBonds = Item != snapshot.Bond;
        IsInBonds = CanBeInBonds && unit == BondsUnit;
        Shown = IsInBonds ? Bonds : Series;
        Periods = [.. PriceHistoryPeriod.All.Where(candidate => candidate.FirstWeek(Series.FirstWeek, Series.LastWeek) is not null)];
        Period = Periods.Contains(PriceHistoryPeriod.Of(period)) ? PriceHistoryPeriod.Of(period) : PriceHistoryPeriod.All[^1];
        FirstWeek = Period.FirstWeek(Series.FirstWeek, Series.LastWeek)!.Value;
        Updates = PriceHistoryCalculator.Updates(Series, settings);
        SetMetadata(snapshot);
        Metadata.OpenGraph.Card = new PageShareCard(
            text["Detail.ShareCardTitle", Name, PriceHistoryFormat.Month(Series.FirstWeek)].Value,
            Pictures.Select(item => ShareCardTiles.Moved(item.PictureKey, (decimal)(item.Prices.Last / item.Prices.Values[0] - 1) * 100m)));
        return Page();
    }

    public string AddressOf(bool inBonds, PriceHistoryPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        var query = new List<string>();
        if (inBonds)
        {
            query.Add(UnitQueryName + "=" + BondsUnit);
        }

        if (period.Slug.Length > 0)
        {
            query.Add(PriceHistoryPeriod.QueryName + "=" + period.Slug);
        }

        return PriceHistoryPaths.Detail(GameSlug, Slug) + (query.Count == 0 ? string.Empty : "?" + string.Join('&', query));
    }

    public string ChangeOf(PriceSeries series, int firstWeek)
    {
        ArgumentNullException.ThrowIfNull(series);
        return PriceHistoryFormat.Change(series.Factor(firstWeek, series.LastWeek) ?? 1);
    }

    /// <summary>What the item costs in a week: "1.39B gp", "128 bonds" or "1,388 for one bond". A group has no price.</summary>
    public string? PriceText(int week)
    {
        if (Item is null)
        {
            return null;
        }

        if (!IsInBonds)
        {
            return text["Coins", PriceHistoryFormat.Coins(Series.At(week))].Value;
        }

        var (number, isPerBond) = PriceHistoryFormat.Bonds(Bonds.At(week));
        return text[isPerBond ? "PerBond" : "Bonds", number].Value;
    }

    /// <summary>The highest or lowest week of all the years, in what the page is counted in.</summary>
    public int ExtremeWeek(bool highest) => Enumerable.Range(Shown.FirstWeek, Shown.Values.Count).MaxBy(week => highest ? Shown.At(week) : -Shown.At(week));

    /// <summary>The values for the script, short enough that a rune and a bow both keep their shape.</summary>
    public static string ValuesOf(PriceSeries series)
    {
        ArgumentNullException.ThrowIfNull(series);
        return string.Join(' ', series.Values.Select(value => value.ToString("G5", CultureInfo.InvariantCulture)));
    }

    private void SetMetadata(PriceHistorySnapshot snapshot)
    {
        this.SetPageType(WebPageTypes.Statistics);
        this.SetGame(GameSlug, snapshot.GameIdentifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Detail.PageTitle", Item?.Name ?? Name].Value);
        var sinceStart = Series.Last / Series.Values[0];
        Metadata.Description = Item == snapshot.Bond
            ? text["Detail.BondDescription", PriceHistoryFormat.Month(Series.FirstWeek), PriceHistoryFormat.Change(sinceStart)].Value
            : text["Detail.PageDescription", Item?.Name ?? Name, PriceHistoryFormat.Month(Series.FirstWeek), PriceHistoryFormat.Change(sinceStart), PriceHistoryFormat.Change(Bonds.Last / Bonds.Values[0])].Value;
        Metadata.CanonicalPath = PriceHistoryPaths.Detail(GameSlug, Slug);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = snapshot.UpdatedAtUtc;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(snapshot.GameName, $"/{GameSlug}/"),
            new BreadcrumbEntry(text["LinkText"].Value, PriceHistoryPaths.Wall(GameSlug)),
            new BreadcrumbEntry(Name, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }
}
