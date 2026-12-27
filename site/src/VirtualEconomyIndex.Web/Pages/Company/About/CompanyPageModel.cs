using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Company.About;

/// <summary>
/// The base of the company pages <c>/about/</c> and <c>/contact/</c> (table "Page types, cache policies and slots": type
/// <c>Company</c>, policy <c>Editorial</c>, no advertising). The text comes from the content file of the page's path.
/// </summary>
public abstract class CompanyPageModel : EditorialPageModel
{
    /// <summary>The path of the About page.</summary>
    public const string AboutPath = "/about/";

    /// <summary>The path of the Contact page.</summary>
    public const string ContactPath = "/contact/";

    /// <summary>Every company page path, in the order of the navigation table.</summary>
    public static IReadOnlyList<string> Paths { get; } = [AboutPath, ContactPath];

    private const string HomePath = "/";

    private readonly IWebPageNodeBuilder webPageNodeBuilder;
    private readonly IStringLocalizer<CompanyPageText> localizer;

    protected CompanyPageModel(
        IContentDocumentService contentDocumentService,
        IPagePatternBuilder pagePatternBuilder,
        IWebPageNodeBuilder webPageNodeBuilder,
        IStringLocalizer<CompanyPageText> localizer)
        : base(contentDocumentService, pagePatternBuilder)
    {
        ArgumentNullException.ThrowIfNull(webPageNodeBuilder);
        ArgumentNullException.ThrowIfNull(localizer);

        this.webPageNodeBuilder = webPageNodeBuilder;
        this.localizer = localizer;
    }

    /// <summary>How the lists of the page look: large figures, unless a page shows cards.</summary>
    public virtual string ListStyle => "prose--figures";

    /// <summary>The visible breadcrumb trail: Home, then the page title.</summary>
    public IReadOnlyList<BreadcrumbItem> Trail { get; private set; } = [];

    /// <summary>The body of the content file, with no <c>InContent</c> advertising slot.</summary>
    public ContentBodyViewModel BodyModel { get; private set; } = new(new ContentBody([], [], 0, []), 0);

    /// <summary>Loads the content file at <paramref name="urlPath"/> and fills the page; returns <c>NotFound()</c> when it is missing or a draft.</summary>
    protected async Task<IActionResult> LoadCompanyPageAsync(string urlPath, CancellationToken cancellationToken)
    {
        this.SetPageType(WebPageTypes.Company);
        this.HideAdvertising();

        var notFound = await LoadDocumentAsync(urlPath, cancellationToken);
        if (notFound is not null)
        {
            return notFound;
        }

        var title = Document.FrontMatter.Title;
        var homeText = localizer["Home"].Value;
        Metadata.Breadcrumb = [new BreadcrumbEntry(homeText, HomePath), new BreadcrumbEntry(title, null)];
        Trail = [new BreadcrumbItem(homeText, HomePath), new BreadcrumbItem(title, null)];
        BodyModel = new ContentBodyViewModel(Document.Body, 0);
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        return Page();
    }
}
