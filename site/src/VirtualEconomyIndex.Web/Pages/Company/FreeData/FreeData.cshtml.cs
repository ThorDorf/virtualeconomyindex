using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>
/// <c>/api/docs/</c>: the documentation of the data interface (task API-028). It is not found while the interface is
/// switched off, and prints every limit from the configuration the interface itself reads.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class FreeDataModel(
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<FreeDataModel> text,
    IOptions<ApiOptions> apiOptions,
    IOptions<ApiKeyOptions> keyOptions,
    IOptions<SeoOptions> seoOptions,
    IOptions<FreshnessOptions> freshnessOptions,
    IConfiguration configuration) : PublicPageModel
{
    public const string PagePath = "/api/docs/";

    private const string ExampleIndexPath = "/indexes/cs2-100";

    public ApiOptions Limits => apiOptions.Value;

    public ApiKeyOptions KeyLimits => keyOptions.Value;

    /// <summary>A key hangs on an account, so there are none while accounts are off.</summary>
    public bool OffersKey => configuration.GetValue<bool>(AccountsOptions.FeatureKey);

    public double PriceExpiryDays => TimeSpan.FromMinutes(freshnessOptions.Value.ExpiredAfterMinutes).TotalDays;

    public string PublicOrigin => seoOptions.Value.PublicOrigin;

    public string BaseAddress => PublicOrigin + ApiRouteGroups.VersionOnePrefix;

    public string ExamplePath => ApiRouteGroups.VersionOnePrefix + ExampleIndexPath;

    public string CommandLineExample => $"curl {BaseAddress}{ExampleIndexPath}";

    public string KeyExample => $"curl -H \"Authorization: Bearer YOUR_KEY\" {BaseAddress}{ExampleIndexPath}";

    /// <summary>How often the file with every price is made.</summary>
    public int PriceFileMinutes => configuration.GetValue<int>("Jobs:PriceFileJob:IntervalSeconds") / 60;

    public string PriceFileCommand => $"curl -H \"Authorization: Bearer YOUR_KEY\" -o cs2-prices.json {PriceFileAddress}";

    public string PriceFileExample => $$"""
        const response = await fetch("{{PriceFileAddress}}", {
          headers: { Authorization: "Bearer YOUR_KEY" }
        });
        const { data } = await response.json();
        console.log(data["AK-47 | Redline (Field-Tested)"].amount);
        """;

    public string BrowserExample => $$"""
        const response = await fetch("{{BaseAddress}}{{ExampleIndexPath}}");
        const { data } = await response.json();
        console.log(data.name, data.currentValue);
        """;

    /// <summary>The credit line as the visitor pastes it.</summary>
    public string CreditExample
    {
        get
        {
            var host = new Uri(PublicOrigin).Host;
            var credit = Limits.AttributionText.Replace(host, $"""<a href="{PublicOrigin}/">{host}</a>""", StringComparison.Ordinal);
            return $"<p>{credit}</p>";
        }
    }

    private string PriceFileAddress => BaseAddress + "/games/cs2/prices";

    public IActionResult OnGet()
    {
        if (!configuration.GetValue<bool>(ApiOptions.EnabledKey))
        {
            return NotFound();
        }

        this.SetPageType(WebPageTypes.Company);
        this.HideAdvertising();
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["Title"].Value);
        Metadata.Description = text["Description"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["Heading"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata, description: Metadata.Description));

        return Page();
    }
}
