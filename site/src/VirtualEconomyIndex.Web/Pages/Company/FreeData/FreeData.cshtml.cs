using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Endpoints.Items;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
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
    IPublicPriceQuery priceQuery,
    ApiAnswers apiAnswers,
    IConfiguration configuration) : PublicPageModel
{
    public const string PagePath = "/api/docs/";

    /// <summary>An item with one version, so that the whole answer fits on a phone.</summary>
    private const string ExampleGame = "cs2";
    private const string ExampleItem = "kilowatt-case";
    private const string ExampleItemPath = $"/games/{ExampleGame}/items/{ExampleItem}";

    public ApiOptions Limits => apiOptions.Value;

    public ApiKeyOptions KeyLimits => keyOptions.Value;

    /// <summary>A key hangs on an account, so there are none while accounts are off.</summary>
    public bool OffersKey => configuration.GetValue<bool>(AccountsOptions.FeatureKey);

    public double PriceExpiryDays => TimeSpan.FromMinutes(freshnessOptions.Value.ExpiredAfterMinutes).TotalDays;

    public string PublicOrigin => seoOptions.Value.PublicOrigin;

    public string BaseAddress => PublicOrigin + ApiRouteGroups.VersionOnePrefix;

    public string ExamplePath => ApiRouteGroups.VersionOnePrefix + ExampleItemPath;

    public string CommandLineExample => $"curl {BaseAddress}{ExampleItemPath}";

    /// <summary>How often the file with every price is made.</summary>
    public int PriceFileMinutes => configuration.GetValue<int>("Jobs:PriceFileJob:IntervalSeconds") / 60;

    /// <summary>What the first request answers right now, or null when it cannot be read.</summary>
    public string? LiveAnswer { get; private set; }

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

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>(ApiOptions.EnabledKey))
        {
            return NotFound();
        }

        if (await priceQuery.GetItemAsync(ExampleGame, ExampleItem, Limits.MinimumMarketplaces, cancellationToken) is { } item)
        {
            LiveAnswer = apiAnswers.ReadablePrices(ItemEndpointModule.ToAnswer(item, apiAnswers));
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
