using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Company.About;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Company.Press;

/// <summary><c>/press/{noteSlug}/</c>: a press note, one published file of <c>content/press/</c>.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class PressNoteModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<CompanyPageText> localizer)
    : CompanyPageModel(contentDocumentService, pagePatternBuilder, webPageNodeBuilder, localizer)
{
    public Task<IActionResult> OnGetAsync(string noteSlug, CancellationToken cancellationToken) =>
        LoadCompanyPageAsync(PressPaths.Note(noteSlug), cancellationToken);
}
