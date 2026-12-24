using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.SealedBoxes.List;

/// <summary>
/// <c>/{game}/{category}/</c> of a kind of sealed box, such as <c>/pokemon/booster-boxes/</c>: every box by set, the newest first,
/// with its price today, its line and what it cost in shops. It takes the place of the general list of a category; the kinds are
/// configuration (<see cref="SealedBoxOptions"/>).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class SealedBoxListModel(
    IItemListQuery query,
    SealedBoxReader boxes,
    SealedBoxRowBuilder rowBuilder,
    IPageIndexStateResolver indexStates,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder structuredData,
    IDisplayFormatter formatter,
    IOptions<SealedBoxOptions> options,
    IOptions<ItemPriceHistoryOptions> historyOptions,
    TimeProvider timeProvider,
    IStringLocalizer<SealedBoxListModel> text) : PublicPageModel
{
    private const int DaysOfYear = 365;

    public string GameSlug { get; private set; } = string.Empty;

    /// <summary>The kind of box, such as "elite-trainer-boxes".</summary>
    public string CategorySlug { get; private set; } = string.Empty;

    /// <summary>The kind of box in words, such as "Elite Trainer Boxes".</summary>
    public string CategoryName { get; private set; } = string.Empty;

    public string Heading { get; private set; } = string.Empty;

    /// <summary>The newest box in one sentence: what it costs today and what it cost in shops.</summary>
    public string? Note { get; private set; }

    public IReadOnlyList<ChoiceItem> Kinds { get; private set; } = [];

    /// <summary>One box of each version, by set.</summary>
    public IReadOnlyList<SealedBoxRow> Rows { get; private set; } = [];

    /// <summary>Two boxes sold together and products of no set.</summary>
    public IReadOnlyList<SealedBoxRow> OtherRows { get; private set; } = [];

    /// <summary>What the line and the change cover, such as "Past year".</summary>
    public string ChangeHeading { get; private set; } = string.Empty;

    /// <summary>The places the shop prices of this page were read.</summary>
    public IReadOnlyList<ShopPriceSourceOptions> Sources { get; private set; } = [];

    public DateTimeOffset UpdatedAt { get; private set; }

    public IStringLocalizer<SealedBoxListModel> Text => text;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string categorySlug, CancellationToken cancellationToken)
    {
        var path = $"/{gameSlug}/{categorySlug}/";
        var freeDays = Math.Min(DaysOfYear, historyOptions.Value.MaximumDays);
        var indexState = await indexStates.ResolveAsync(path, cancellationToken);
        var list = indexState == IndexState.Hidden ? null : await query.GetAsync(
            gameSlug,
            categorySlug,
            new ItemListFilter(null, null, null) { IsFixed = true, HistoryDays = freeDays },
            ItemListSort.PriceDescending,
            new PagedRequest(1, options.Value.MaximumProductCount),
            cancellationToken);
        var priced = (list?.Items ?? [])
            .Where(item => item.ReferencePrice is not null)
            .Select(item => (Item: item, Product: SealedTradingCardProduct.TryRead(item.AttributesJson)))
            .Where(entry => entry.Product is not null)
            .Select(entry => (entry.Item, Product: entry.Product!, Box: boxes.Read(gameSlug, categorySlug, entry.Item.Name, entry.Product!)!))
            .OrderByDescending(entry => entry.Product.SetReleasedOn)
            .ThenBy(entry => entry.Box.SetName, StringComparer.Ordinal)
            .ThenBy(entry => entry.Item.ReferencePrice!.Amount)
            .ToList();
        var main = priced.Where(entry => !entry.Box.IsOther).ToList();
        if (list?.Category is null || main.Count == 0)
        {
            return NotFound();
        }

        // The heading promises no more than the prices reach: while a year is being imported, the oldest one may be 90 days old.
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var reachDays = main.SelectMany(entry => entry.Item.Sparkline).Select(point => today.DayNumber - point.Date.DayNumber).DefaultIfEmpty(1).Max();
        var historyDays = reachDays + historyOptions.Value.AllowedMissingDays >= freeDays ? freeDays : Math.Max(1, reachDays);

        SealedBoxRow RowOf((ItemListItemReadModel Item, SealedTradingCardProduct Product, SealedBox Box) entry) =>
            rowBuilder.Build(gameSlug, entry.Item, entry.Product, entry.Box, historyDays);
        Rows = [.. main.Select(RowOf)];
        OtherRows = [.. priced.Where(entry => entry.Box.IsOther).Select(RowOf)];
        Sources = [.. main.Select(entry => entry.Box.ShopPriceSource).OfType<string>().Distinct(StringComparer.Ordinal).Select(name => options.Value.Sources[name])];
        ChangeHeading = historyDays == DaysOfYear ? text["ColumnYear"].Value : text["ColumnDays", historyDays].Value;
        UpdatedAt = new DateTimeOffset(DateTime.SpecifyKind(main.Max(entry => entry.Item.ReferencePrice!.ObservedAtUtc), DateTimeKind.Utc));

        var game = list.Game;
        GameSlug = gameSlug;
        CategorySlug = categorySlug;
        CategoryName = list.Category.Name;
        Heading = text[categorySlug + ".Heading", game.ShortName].Value;
        var newest = main[0];
        Note = newest.Box.ShopPrice is { } shopPrice
            ? text["Note", newest.Box.SetName, formatter.FormatPrice(newest.Item.ReferencePrice!.Amount), formatter.FormatPrice(shopPrice)].Value
            : null;
        Kinds = [.. options.Value.KindsOf(gameSlug).Select(slug => new ChoiceItem(text[slug + ".Choice"].Value, $"/{gameSlug}/{slug}/", slug == categorySlug))];

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, game.Identifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text[categorySlug + ".PageTitle", game.ShortName].Value);
        Metadata.Description = text[
            categorySlug + ".PageDescription",
            game.ShortName,
            main.Count,
            formatter.FormatPrice(main.Min(entry => entry.Item.ReferencePrice!.Amount)),
            formatter.FormatPrice(main.Max(entry => entry.Item.ReferencePrice!.Amount))].Value;
        Metadata.CanonicalPath = path;
        Metadata.IndexState = indexState;
        Metadata.ContentModifiedAtUtc = UpdatedAt.UtcDateTime;
        Metadata.CacheTags.Add(CacheTags.Catalogue(game.Identifier));
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(game.Name, $"/{gameSlug}/"),
            new BreadcrumbEntry(list.Category.Name, null),
        ];
        foreach (var node in structuredData.Build(Metadata, Heading, Rows.Count, [.. main.Zip(Rows, (entry, row) => new ItemListEntry(entry.Item.Name, row.Url))]))
        {
            Metadata.StructuredData.Add(node);
        }

        Metadata.OpenGraph.Card = new PageShareCard(Heading, main.Select(entry => formatter.Priced(entry.Item.ImageSourceUrl, entry.Item.ReferencePrice!.Amount)));
        return Page();
    }
}
