using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>
/// <c>/legal/{documentSlug}/</c>: one of the five legal documents, rendered from its file in <c>content/legal/</c>.
/// The text is not advertising, so no slot is shown; a draft file (until the owner's legal review) answers 404.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class LegalDocumentModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<LegalDocumentModel> text) : EditorialPageModel(contentDocumentService, pagePatternBuilder)
{
    /// <summary>The visible breadcrumb trail: Home, then the document title (the last crumb is the current page).</summary>
    public IReadOnlyList<BreadcrumbItem> Trail { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string documentSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(documentSlug);

        // A slug outside the five of decisions section 5 is not found before any content query.
        if (!LegalDocumentSlugs.Contains(documentSlug))
        {
            return NotFound();
        }

        var notFound = await LoadDocumentAsync(LegalDocumentSlugs.UrlPathFor(documentSlug), cancellationToken);
        if (notFound is not null)
        {
            return notFound;
        }

        this.SetPageType(WebPageTypes.Legal);
        this.HideAdvertising();

        var title = Document.FrontMatter.Title;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(title, null),
        ];
        Trail = Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList();
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }
}
