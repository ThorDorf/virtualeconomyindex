using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>
/// The item page <c>/{game}/items/{item}/</c> (task WEB-020; product specification section 3.4): sections 1 to 5 and the
/// host of the later sections. The item page lists several variants, so it carries a <c>Product</c> node only when the item
/// has exactly one variant (decision SEO-4).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]
public sealed class ItemModel(
    ItemPageContextFactory contextFactory,
    ItemPageBodyBuilder bodyBuilder,
    IPageSectionLoader<ItemPageContext> sectionLoader,
    IPagePatternBuilder pagePatternBuilder,
    IImageAlternativeTextBuilder imageAlternativeTextBuilder,
    IProductNodeBuilder productNodeBuilder,
    Features.Images.IItemImageUrlProvider imageUrlProvider,
    Components.Formatting.IDisplayFormatter formatter,
    ShareCardLinks shareCardLinks,
    IStringLocalizer<ItemModel> text,
    LeagueNames leagueNames,
    IOptions<CurrencyLadderOptions> currencyLadders,
    IOptions<ItemPageOptions> options) : PublicPageModel
{
    private const string CurrencyWording = ".Currency";

    public ItemPageBodyModel Body { get; private set; } = null!;

    /// <summary>Whether players pay with the item, so they search for its price in the unit of the game, such as Divine Orbs in Exalted Orbs.</summary>
    private bool IsCurrency(ItemPageReadModel item) =>
        currencyLadders.Value.Games.TryGetValue(item.Game.Slug, out var ladder) && ladder.Unit != item.Item.Name && ladder.Plurals.ContainsKey(item.Item.Name);

    /// <summary>"120 platinum at rank 5 and 7 platinum unranked", or null when the item does not trade at two ranks with a price each.</summary>
    private string? DescribeRanks(ItemPageReadModel item, ItemPageVariantReadModel? shown)
    {
        var ranks = item.Variants
            .Select(variant => (Variant: variant, GameAttributeSerializer.Deserialize<WarframeVariant>(variant.AttributesJson)?.Rank, Price: variant.LowestPrice ?? variant.ReferencePrice))
            .Where(entry => entry is { Rank: not null, Price: not null })
            .OrderByDescending(entry => entry.Variant.Identifier == shown?.Identifier)
            .Select(entry => text[entry.Rank == 0 ? "PriceUnranked" : "PriceAtRank", formatter.FormatPrice(entry.Price!.Amount), entry.Rank!.Value].Value)
            .ToList();
        return ranks.Count == 2 ? text["PricesOfTwoRanks", ranks[0], ranks[1]].Value : null;
    }

    /// <summary>How much price history the page shows, in the words of the description; a history shorter than a month has no length.</summary>
    private string DescribeHistory(int months) => months switch
    {
        ItemHistoryRanges.MonthsOfYear => text["HistoryYear"].Value,
        > 1 => text["HistoryMonths", months].Value,
        1 => text["HistoryMonth"].Value,
        _ => text["HistoryYoung"].Value,
    };

    public async Task<IActionResult> OnGetAsync(string gameSlug, string itemSlug, string? range, CancellationToken cancellationToken, [FromQuery(Name = ItemPageContextFactory.VariantParameter)] string? variantSlug = null, [FromQuery(Name = ItemPageContextFactory.CompareParameter)] string? compare = null)
    {
        if (!ItemPageContextFactory.TryParseItemRange(range, out var chartRange))
        {
            return NotFound();
        }

        var context = await contextFactory.CreateAsync(gameSlug, itemSlug, chartRange, cancellationToken, variantSlug);
        if (context is null)
        {
            return NotFound();
        }

        context = context with { Compare = compare };
        var item = context.Item;
        var variant = context.SelectedVariant;
        var path = ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug);
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["item"] = item.Item.Name,
            ["gameTag"] = item.Game.ShortName,
            ["wording"] = IsCurrency(item) ? item.Game.ShortName + CurrencyWording : GameText.WordingOf(item.Game.ShortName, item.Item.AttributesJson),
            ["league"] = leagueNames.Of(item.Game.Slug),
            ["gameName"] = item.Game.Name,
            ["low"] = formatter.FormatPrice(variant?.LowestPrice?.Amount ?? variant?.ReferencePrice?.Amount),
            ["marketplaceCount"] = (variant?.MarketplaceCount ?? 0).ToString(CultureInfo.InvariantCulture),
            ["contents"] = text[item.Variants.Count > 1 ? "DescriptionContentsExteriors" : "DescriptionContentsOneVersion"].Value,
        };

        if (options.Value.GamesWithRanks.Contains(item.Game.Slug, StringComparer.Ordinal) && DescribeRanks(item, variant) is { } ranks)
        {
            values["wording"] += GameText.RanksSuffix;
            values["ranks"] = ranks;
        }

        var pattern = formatter.PricesAreConvertible ? PagePatternType.Item : PagePatternType.ItemInGameCurrency;
        var heading = pagePatternBuilder.BuildHeading(pattern, values);
        var imageAlternativeText = formatter.PricesAreConvertible
            ? imageAlternativeTextBuilder.ForItem(item.Item.Name, item.Game.Name, variantSlug is null ? null : variant?.Label)
            : item.Item.Name;
        var sections = await sectionLoader.LoadAsync(context, cancellationToken);
        Body = bodyBuilder.Build(context, sections, heading, imageAlternativeText);
        values["history"] = DescribeHistory(sections.Select(section => section.Model).OfType<PriceHistoryModel>().FirstOrDefault()?.Months ?? 0);

        this.SetPageType(WebPageTypes.Item);
        this.SetGame(item.Game.Slug, item.Game.Identifier);
        Metadata.Title = pagePatternBuilder.BuildTitle(pattern, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(pattern, values);
        Metadata.CanonicalPath = path;
        Metadata.IndexState = compare is null || item.IndexState == IndexState.Hidden ? item.IndexState : IndexState.NoIndex;
        Metadata.Breadcrumb = BuildBreadcrumb(item.Breadcrumb, item.Item.Name);
        Metadata.CacheTags.Add(CacheTags.Item(item.Item.Identifier));
        Metadata.CacheTags.Add(CacheTags.Prices(item.Game.Identifier));
        Metadata.ContentModifiedAtUtc = Body.DataUpdatedAtUtc;
        Metadata.OpenGraph.ImageAlternativeText = imageAlternativeText;
        // The card shows the default variant.
        if (variantSlug is null && variant?.ReferencePrice is not null)
        {
            Metadata.OpenGraph.ImagePath = shareCardLinks.ForItem(item.Game.Slug, item.Item.Slug);
        }

        // The Product node needs an image path on this site; the structured data builder makes it absolute.
        var productImagePath = imageUrlProvider.GetUrl(item.Item.ImageSourceUrl, options.Value.ProductImageWidthPixels);
        var nodes = item.Variants.Count == 1 && variant is not null && productImagePath is not null && productImagePath.StartsWith('/')
            ? productNodeBuilder.BuildProductNodes(Metadata, new ProductFacts(
                Name: item.Item.Name,
                Description: Metadata.Description,
                ImagePath: productImagePath,
                Path: path,
                CategoryTrail: [item.Game.Name, .. item.Breadcrumb.Skip(1).Select(entry => entry.Name)],
                Properties: item.Item.RarityName is null ? [] : [new KeyValuePair<string, string>(text["RarityProperty"].Value, item.Item.RarityName)],

                // An offer needs an international currency; a price in a game's own currency is not one.
                LowestPrice: formatter.PricesAreConvertible ? variant.LowestPrice?.Amount : null,
                HighestPrice: null,
                OfferCount: variant.TotalQuantity))
            : productNodeBuilder.BuildForItemPage(Metadata, Metadata.Description);
        foreach (var node in nodes)
        {
            Metadata.StructuredData.Add(node);
        }

        return Page();
    }

    private List<BreadcrumbEntry> BuildBreadcrumb(IReadOnlyList<BreadcrumbEntryReadModel> trail, string itemName)
    {
        var entries = new List<BreadcrumbEntry> { new(text["BreadcrumbHome"].Value, "/") };
        foreach (var entry in trail)
        {
            entries.Add(new BreadcrumbEntry(entry.Name, entry.Path));
        }

        // The read model ends at the item; the last entry has no path (convention W2).
        if (entries.Count > 1 && entries[^1].Text == itemName)
        {
            entries[^1] = entries[^1] with { Path = null };
        }
        else
        {
            entries.Add(new BreadcrumbEntry(itemName, null));
        }

        return entries;
    }
}
