using System.Globalization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary><c>/glossary/</c>: every published term, grouped by its first letter (task WEB-042 step 5).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class GlossaryHubModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<GlossaryHubModel> text) : PublicPageModel
{
    /// <summary>The groups of terms, by first letter in alphabetical order; empty when no term is published.</summary>
    public IReadOnlyList<GlossaryLetterGroup> Groups { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var terms = await GlossaryTermList.ReadAllAsync(contentDocumentService, cancellationToken);
        Groups = terms
            .OrderBy(term => term.Title, StringComparer.OrdinalIgnoreCase)
            .GroupBy(term => char.ToUpper(term.Title.FirstOrDefault(' '), CultureInfo.InvariantCulture).ToString())
            .Select(group => new GlossaryLetterGroup(group.Key, group.ToList()))
            .ToList();

        this.SetPageType(WebPageTypes.EditorialHub);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = GlossaryPaths.Hub;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.CacheTags.Add(CacheTags.Content);
        if (terms.Count > 0)
        {
            Metadata.ContentModifiedAtUtc = terms.Max(term => term.UpdatedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["Heading"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }
}
