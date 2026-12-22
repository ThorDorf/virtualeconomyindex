using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Company.Pricing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.Pricing;

/// <summary>The switches and query parameters of the pricing page (task WEB-053, convention W12 a).</summary>
public sealed class PricingModelTests
{
    [Theory]
    [InlineData(false, "")]
    [InlineData(true, "?billing=weekly")]
    [InlineData(true, "?billing=monthly")]
    [InlineData(true, "?currency=usd")]
    [InlineData(true, "?billing=annual&billing=annual")]
    public async Task A_switched_off_page_or_an_unknown_value_is_not_found(bool preLaunchEnabled, string queryString)
    {
        // Nothing but the options and the configuration is read before the page answers 404.
        var model = new PricingModel(
            null!,
            null!,
            null!,
            null!,
            Options.Create(new PricingPageOptions { PreLaunchEnabled = preLaunchEnabled }),
            new ConfigurationBuilder().Build());
        model.PageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext { Request = { QueryString = new QueryString(queryString) } },
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };

        Assert.IsType<NotFoundResult>(await model.OnGetAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task The_footer_link_exists_only_with_billing(bool billing, int expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Features:Billing", billing ? "true" : "false")])
            .Build();

        var entries = await new PricingNavigationEntryProvider(configuration).GetEntriesAsync(CancellationToken.None);

        Assert.Equal(expected, entries.Count);
    }
}
