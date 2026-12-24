using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Case;
using VirtualEconomyIndex.Web.Seo.StructuredData.Product;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>
/// The case page <c>/{game}/cases/{case}/</c> (task WEB-027; product specification section 3.6, sections 1 to 4) and the
/// host of the later sections. A case carries a <c>Product</c> node only as <see cref="ICaseNodeBuilder"/> allows (decision SEO-4).
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemPage)]
public sealed class CaseModel(
    CasePageContextFactory contextFactory,
    CasePageBodyBuilder bodyBuilder,
    IPageSectionLoader<CasePageContext> sectionLoader,
    IPagePatternBuilder pagePatternBuilder,
    IImageAlternativeTextBuilder imageAlternativeTextBuilder,
    ICaseNodeBuilder caseNodeBuilder,
    IProductNodeBuilder productNodeBuilder,
    Features.Images.IItemImageUrlProvider imageUrlProvider,
    Components.Formatting.IDisplayFormatter formatter,
    ShareCardLinks shareCardLinks,
    IStringLocalizer<CaseModel> text,
    IOptions<CasePageOptions> options) : PublicPageModel
{
    public CasePageBodyModel Body { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string gameSlug, string containerSlug, string? range, CancellationToken cancellationToken)
    {
        if (!ItemPageContextFactory.TryParseItemRange(range, out var chartRange))
        {
            return NotFound();
        }

        var context = await contextFactory.CreateAsync(gameSlug, containerSlug, chartRange, cancellationToken);
        if (context is null)
        {
            return NotFound();
        }

        var page = context.Container;
        var name = page.Container.Name;
        var path = CasePageBodyBuilder.CasePath(page.Game.Slug, page.Container.Slug);
        var skinCount = page.Tiers.Sum(tier => tier.Items.Count);
        var marketplaceCount = context.Comparison?.Rows.Count ?? 0;
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["case"] = name,
            ["gameTag"] = page.Game.ShortName,
            ["price"] = formatter.FormatPrice(page.ReferencePrice?.Amount),
            ["count"] = skinCount.ToString(CultureInfo.InvariantCulture),
        };

        var pattern = page.Valuation is null ? PagePatternType.CaseWithoutExpectedValue : PagePatternType.Case;
        var heading = pagePatternBuilder.BuildHeading(pattern, values);
        var imageAlternativeText = imageAlternativeTextBuilder.ForCase(name, page.Game.Name);
        var sections = await sectionLoader.LoadAsync(context, cancellationToken);
        Body = bodyBuilder.Build(context, sections, heading, imageAlternativeText);

        this.SetPageType(WebPageTypes.Case);
        this.SetGame(page.Game.Slug, page.Game.Identifier);
        Metadata.Title = pagePatternBuilder.BuildTitle(pattern, values);
        Metadata.Description = pagePatternBuilder.BuildDescription(pattern, values);
        Metadata.CanonicalPath = path;
        Metadata.IndexState = page.IndexState;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(page.Game.Name, "/" + page.Game.Slug + "/"),
            new BreadcrumbEntry(text["BreadcrumbCases"].Value, "/" + page.Game.Slug + "/cases/"),
            new BreadcrumbEntry(name, null),
        ];
        Metadata.CacheTags.Add(CacheTags.Item(page.Container.ItemIdentifier));
        Metadata.CacheTags.Add(CacheTags.Prices(page.Game.Identifier));
        Metadata.ContentModifiedAtUtc = Body.DataUpdatedAtUtc;
        Metadata.OpenGraph.ImageAlternativeText = imageAlternativeText;
        if (page.ReferencePrice is not null)
        {
            Metadata.OpenGraph.ImagePath = shareCardLinks.ForCase(page.Game.Slug, page.Container.Slug);
        }

        // The Product node needs an image path on this site; the structured data builder makes it absolute. Its description
        // is the neutral catalogue sentence of the .resx: no odds, return figure or gambling word (decision SEO-4).
        var productImagePath = imageUrlProvider.GetUrl(page.Container.ImageSourceUrl, options.Value.ProductImageWidthPixels);
        var productDescription = text["ProductDescription", name, page.Game.Name, skinCount, marketplaceCount].Value;
        var rows = context.Comparison?.Rows ?? [];
        var nodes = productImagePath is not null && productImagePath.StartsWith('/')
            ? caseNodeBuilder.Build(Metadata, page.Container.Slug, new ProductFacts(
                Name: name,
                Description: productDescription,
                ImagePath: productImagePath,
                Path: path,
                CategoryTrail: [page.Game.Name, text["ProductCategory"].Value],
                Properties: [],
                LowestPrice: rows.Count > 0 ? rows.Min(row => row.ListedAsk.Amount) : null,
                HighestPrice: rows.Count > 0 ? rows.Max(row => row.ListedAsk.Amount) : null,
                OfferCount: rows.Sum(row => row.Quantity ?? 0)))
            : productNodeBuilder.BuildForItemPage(Metadata, Metadata.Description);
        foreach (var node in nodes)
        {
            Metadata.StructuredData.Add(node);
        }

        return Page();
    }
}
