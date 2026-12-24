using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;

namespace VirtualEconomyIndex.Web.Pages.Items.Variant;

/// <summary>
/// The variant page <c>/{game}/items/{item}/{variant}/</c> (task WEB-024; product specification section 3.5): the item page
/// body for one variant with its own canonical. Its index state comes from <see cref="IVariantPageQuery"/> (a variant page
/// is <c>NoIndex</c> until the gate releases it, decision URL-2) and it carries the <c>Product</c> node (decision SEO-4).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]
public sealed class VariantModel(
    IVariantPageQuery variantPageQuery,
    ItemPageContextFactory contextFactory,
    ItemPageBodyBuilder bodyBuilder,
    IPageSectionLoader<ItemPageContext> sectionLoader,
    IPagePatternBuilder pagePatternBuilder,
    IImageAlternativeTextBuilder imageAlternativeTextBuilder,
    IProductNodeBuilder productNodeBuilder,
    ShareCardLinks shareCardLinks,
    Features.Images.IItemImageUrlProvider imageUrlProvider,
    Components.Formatting.IDisplayFormatter formatter,
    IStringLocalizer<VariantModel> text,
    IOptions<ItemPageOptions> itemPageOptions,
    IOptions<SeoOptions> seoOptions) : PublicPageModel
{
    public ItemPageBodyModel Body { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string itemSlug, string variantSlug, string? range, CancellationToken cancellationToken, [FromQuery(Name = ItemPageContextFactory.CompareParameter)] string? compare = null)
    {
        if (!ItemPageContextFactory.TryParseItemRange(range, out var chartRange))
        {
            return NotFound();
        }

        var variantPage = await variantPageQuery.GetAsync(gameSlug, itemSlug, variantSlug, cancellationToken);
        if (variantPage is null)
        {
            return NotFound();
        }

        var itemContext = await contextFactory.CreateAsync(gameSlug, itemSlug, chartRange, cancellationToken);
        var context = itemContext is null ? null : VariantPageContextBuilder.Build(itemContext, variantPage);
        if (context?.SelectedVariant is null)
        {
            return NotFound();
        }

        context = context with { Compare = compare };
        var item = context.Item;
        var variant = context.SelectedVariant;
        var path = ItemPageBodyBuilder.VariantPath(item.Game.Slug, item.Item.Slug, variant.Slug);
        var lowest = variant.LowestPrice;
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["item"] = item.Item.Name,
            ["variant"] = variantPage.Variant.Label,
            ["gameTag"] = item.Game.ShortName,
            ["wording"] = GameText.WordingOf(item.Game.ShortName, item.Item.AttributesJson),
            ["low"] = formatter.FormatPrice(lowest?.Amount ?? variant.ReferencePrice?.Amount),
            ["cheapestMarketplace"] = lowest?.MarketplaceName ?? text["CheapestMarketplaceFallback"].Value,
            ["marketplaceCount"] = variant.MarketplaceCount.ToString(CultureInfo.InvariantCulture),
        };

        var heading = pagePatternBuilder.BuildHeading(PagePatternType.Variant, values);
        var imageAlternativeText = imageAlternativeTextBuilder.ForItem(item.Item.Name, item.Game.Name, variantPage.Variant.Label);
        var sections = await sectionLoader.LoadAsync(context, cancellationToken);
        Body = bodyBuilder.Build(context, sections, heading, imageAlternativeText);

        this.SetPageType(WebPageTypes.Variant);
        this.SetGame(item.Game.Slug, item.Game.Identifier);
        Metadata.Title = pagePatternBuilder.BuildTitle(PagePatternType.Variant, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(PagePatternType.Variant, values);

        // The canonical is the variant's own path (playbook 3.6, decision URL-2). The page of an only version, and
        // of the version the item page shows in a game with its own currency, repeats the item page. So it names that page, and says index like it: noindex beside the address of another page would contradict it.
        var isShownOnItemPage = !formatter.PricesAreConvertible && variant.Identifier == item.DefaultVariantIdentifier;
        var repeatsItemPage = (item.Variants.Count == 1 || isShownOnItemPage) && item.IndexState == IndexState.Indexable
            && compare is null && variantPage.IndexState != IndexState.Hidden;
        Metadata.CanonicalPath = repeatsItemPage ? ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug) : path;
        Metadata.IndexState = repeatsItemPage ? IndexState.Indexable
            : compare is null || variantPage.IndexState == IndexState.Hidden ? variantPage.IndexState
            : IndexState.NoIndex;
        Metadata.Breadcrumb = BuildBreadcrumb(item.Breadcrumb, variantPage.Variant.Label);
        Metadata.CacheTags.Add(CacheTags.Item(item.Item.Identifier));
        Metadata.CacheTags.Add(CacheTags.Prices(item.Game.Identifier));
        Metadata.ContentModifiedAtUtc = Body.DataUpdatedAtUtc;
        Metadata.OpenGraph.ImageAlternativeText = imageAlternativeText;
        if (variantPage.IndexState != IndexState.Hidden && variantPage.ReferencePrice is not null)
        {
            Metadata.OpenGraph.ImagePath = shareCardLinks.ForVariant(item.Game.Slug, item.Item.Slug, variant.Slug);
        }

        // The price goes into the Product node only for an indexable page that has a current price (decision SEO-4).
        var hasCurrentPrice = lowest is not null;
        var includePrice = variantPage.IndexState == IndexState.Indexable && hasCurrentPrice;
        var productImagePath = imageUrlProvider.GetUrl(item.Item.ImageSourceUrl, itemPageOptions.Value.ProductImageWidthPixels);
        var imagePath = productImagePath is not null && productImagePath.StartsWith('/') ? productImagePath : seoOptions.Value.DefaultSocialImagePath;
        var facts = new ProductFacts(
            Name: $"{item.Item.Name} ({variantPage.Variant.Label})",
            Description: Metadata.Description,
            ImagePath: imagePath,
            Path: path,
            CategoryTrail: [item.Game.Name, .. item.Breadcrumb.Skip(1).Select(entry => entry.Name)],
            Properties: item.Item.RarityName is null ? [] : [new KeyValuePair<string, string>(text["RarityProperty"].Value, item.Item.RarityName)],

            // An offer needs an international currency; a price in a game's own currency is not one.
            LowestPrice: includePrice && formatter.PricesAreConvertible ? lowest!.Amount : null,
            HighestPrice: includePrice ? (context.Comparison?.Rows.Max(row => (decimal?)row.ListedAsk.Amount) ?? lowest!.Amount) : null,
            OfferCount: includePrice ? variant.TotalQuantity : 0);
        foreach (var node in productNodeBuilder.BuildForVariantPage(Metadata, facts))
        {
            Metadata.StructuredData.Add(node);
        }

        return Page();
    }

    private List<BreadcrumbEntry> BuildBreadcrumb(IReadOnlyList<BreadcrumbEntryReadModel> trail, string variantName)
    {
        // The read model trail ends at the item, which keeps its path; the variant is the last entry without one (convention W2).
        var entries = new List<BreadcrumbEntry> { new(text["BreadcrumbHome"].Value, "/") };
        foreach (var entry in trail)
        {
            entries.Add(new BreadcrumbEntry(entry.Name, entry.Path));
        }

        entries.Add(new BreadcrumbEntry(variantName, null));
        return entries;
    }
}
