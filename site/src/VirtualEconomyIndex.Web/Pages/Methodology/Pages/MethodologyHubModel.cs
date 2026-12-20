using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

/// <summary><c>/methodology/</c>: the text of <c>content/methodology/index.md</c> with a breadcrumb (task WEB-012).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class MethodologyHubModel : EditorialPageModel
{
    private readonly IWebPageNodeBuilder webPageNodeBuilder;
    private readonly IStringLocalizer<MethodologyHubModel> text;

    public MethodologyHubModel(
        IContentDocumentService contentDocumentService,
        IPagePatternBuilder pagePatternBuilder,
        IWebPageNodeBuilder webPageNodeBuilder,
        IStringLocalizer<MethodologyHubModel> text)
        : base(contentDocumentService, pagePatternBuilder)
    {
        ArgumentNullException.ThrowIfNull(webPageNodeBuilder);
        ArgumentNullException.ThrowIfNull(text);

        this.webPageNodeBuilder = webPageNodeBuilder;
        this.text = text;
    }

    /// <summary>The trail of the visible breadcrumb.</summary>
    public IReadOnlyList<BreadcrumbEntry> Trail => Metadata.Breadcrumb;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var notFound = await LoadDocumentAsync(MethodologyPaths.Hub, cancellationToken);
        if (notFound is not null)
        {
            return notFound;
        }

        this.SetPageType(WebPageTypes.EditorialHub);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(Document.FrontMatter.Title, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }
}
