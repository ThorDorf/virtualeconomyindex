using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Company.Pricing;

/// <summary>
/// <c>/pricing/</c> (task WEB-053): the shell of the pricing page. Until <c>Features:Billing</c> is true it offers
/// nothing for sale; plans are hosted sections of later tasks.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class PricingModel(
    IPageSectionLoader<PricingPageContext> sectionLoader,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<PricingModel> text,
    IOptions<PricingPageOptions> options,
    IConfiguration configuration) : PublicPageModel
{
    public const string PricingPath = "/pricing/";

    public const string BillingEnabledKey = "Features:Billing";

    public const string ContentCacheTag = "content";

    public bool IsBillingEnabled { get; private set; }

    public IReadOnlyList<RenderedPageSection> Sections { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        IsBillingEnabled = configuration.GetValue<bool>(BillingEnabledKey);
        if (!IsBillingEnabled && !options.Value.PreLaunchEnabled)
        {
            return NotFound();
        }

        // A missing parameter means monthly and United States dollars (decision URL-3); only the other value is allowed.
        if (!IsAbsentOr("billing", "annual") || !IsAbsentOr("currency", "eur"))
        {
            return NotFound();
        }

        var context = new PricingPageContext(
            Request.Query.ContainsKey("billing"),
            Request.Query.ContainsKey("currency") ? "EUR" : "USD",
            IsBillingEnabled);
        Sections = await sectionLoader.LoadAsync(context, cancellationToken);

        this.SetPageType(WebPageTypes.Pricing);
        this.HideAdvertising();
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value);
        Metadata.Description = text[IsBillingEnabled ? "Description" : "DescriptionBeforeBilling"].Value;
        Metadata.CanonicalPath = PricingPath;
        Metadata.IndexState = IsBillingEnabled ? IndexState.Indexable : IndexState.NoIndex;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["Heading"].Value, null),
        ];
        Metadata.CacheTags.Add(ContentCacheTag);
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));

        return Page();
    }

    private bool IsAbsentOr(string parameterName, string allowedValue) =>
        !Request.Query.TryGetValue(parameterName, out var values)
        || (values.Count == 1 && string.Equals(values[0], allowedValue, StringComparison.Ordinal));
}
