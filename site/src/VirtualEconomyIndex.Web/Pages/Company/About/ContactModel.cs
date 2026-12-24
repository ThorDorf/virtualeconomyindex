using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Company.About;

[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class ContactModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<CompanyPageText> localizer)
    : CompanyPageModel(contentDocumentService, pagePatternBuilder, webPageNodeBuilder, localizer)
{
    public override string ListStyle => "prose--cards";

    public Task<IActionResult> OnGetAsync(CancellationToken cancellationToken) => LoadCompanyPageAsync(ContactPath, cancellationToken);
}
