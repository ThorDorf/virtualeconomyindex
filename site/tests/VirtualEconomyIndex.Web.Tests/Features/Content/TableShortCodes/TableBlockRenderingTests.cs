using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Tests.Hosting;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

/// <summary>The registration in the real host, and the markup of the three partials.</summary>
public sealed class TableBlockRenderingTests : IDisposable
{
    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("marketplace-fees")]
    [InlineData("marketplace-price-levels")]
    [InlineData("case-returns")]
    [InlineData("case-prices")]
    [InlineData("movers")]
    [InlineData("index-constituents")]
    [InlineData("variant-prices")]
    [InlineData("marketplace-comparison")]
    [InlineData("data-sources")]
    [InlineData("paying-marketplaces")]
    public void The_host_has_exactly_one_resolver_for_each_table(string key)
    {
        using var scope = factory.Services.CreateScope();
        var invocation = new ShortCodeInvocation("table", [key], IsBlock: true);

        Assert.Single(scope.ServiceProvider.GetServices<IShortCodeResolver>(), resolver => resolver.CanResolve(invocation));
    }

    [Fact]
    public void A_table_without_a_source_has_no_resolver()
    {
        using var scope = factory.Services.CreateScope();
        var resolvers = scope.ServiceProvider.GetServices<IShortCodeResolver>().ToList();

        Assert.DoesNotContain(resolvers, resolver => resolver.CanResolve(new ShortCodeInvocation("table", ["no-such-table"], IsBlock: true)));
        Assert.DoesNotContain(resolvers, resolver => resolver.CanResolve(new ShortCodeInvocation("table", [], IsBlock: true)));
    }

    [Fact]
    public async Task The_table_block_is_one_compact_table_with_its_source_note()
    {
        var model = await BuildTableAsync(new MarketplaceFeesTableSource(new FakeMarketplaces(Marketplace("Alpha"), Marketplace("Beta")), Table()));

        using var document = await RenderAsync("~/Pages/EditorialBlocks/Tables/_TableBlock.cshtml", model);

        var table = Assert.Single(document.QuerySelectorAll("table"));
        Assert.Contains("data-table--compact", table.ClassName, StringComparison.Ordinal);
        Assert.Equal(2, table.QuerySelectorAll("tbody tr").Length);
        Assert.Equal(8, table.QuerySelectorAll("tbody td").Count(cell => cell.TextContent.Trim() == "Not confirmed"));
        Assert.Equal(model.SourceNote, document.QuerySelector("p > small")!.TextContent);
        Assert.Empty(document.QuerySelectorAll("[style]"));
    }

    [Fact]
    public async Task The_link_to_every_column_shows_every_column()
    {
        var model = await BuildTableAsync(new MarketplaceFeesTableSource(new FakeMarketplaces(Marketplace("Alpha")), Table()));

        using var document = await RenderAsync("~/Pages/EditorialBlocks/Tables/_TableBlock.cshtml", model, "?columns=all");

        Assert.Contains("data-table--all-columns", document.QuerySelector("table")!.ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_comparison_block_shows_the_affiliate_disclosure_before_the_table()
    {
        var offer = new MarketplaceOffer("Alpha", null, null, 10m, null, 10m, 4, new DateTimeOffset(ObservedAtUtc, TimeSpan.Zero), "/go/alpha/", true, false);
        var model = new MarketplaceComparisonBlockViewModel("AK-47 | Redline", [offer], "/methodology/marketplace-fees/");

        using var document = await RenderAsync("~/Pages/EditorialBlocks/Tables/_MarketplaceComparisonBlock.cshtml", model);

        Assert.Contains("AK-47 | Redline", Assert.Single(document.QuerySelectorAll("table")).TextContent, StringComparison.Ordinal);
        Assert.Contains("sponsored", document.QuerySelector("a[href='/go/alpha/']")!.GetAttribute("rel"), StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll("affiliate-disclosure"));
    }

    [Fact]
    public async Task The_paying_marketplaces_block_prints_a_list_or_the_sentence_that_there_are_none()
    {
        using var document = await RenderAsync("~/Pages/EditorialBlocks/Tables/_PayingMarketplacesBlock.cshtml", "paying-marketplaces");

        Assert.Single(document.QuerySelectorAll(".paying-marketplace-list, .paying-marketplace-list-empty"));
    }

    private async Task<IHtmlDocument> RenderAsync(string path, object model, string query = "")
    {
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var actionContext = new ActionContext(new DefaultHttpContext { RequestServices = services }, new RouteData(), new ActionDescriptor());
        actionContext.HttpContext.Request.QueryString = new QueryString(query);
        var view = services.GetRequiredService<IRazorViewEngine>().GetView(null, path, isMainPage: false).EnsureSuccessful([]).View!;
        var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = model };
        var temporaryData = services.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(actionContext.HttpContext);
        await using var writer = new StringWriter();
        await view.RenderAsync(new ViewContext(actionContext, view, viewData, temporaryData, writer, new HtmlHelperOptions()));
        return new HtmlParser().ParseDocument(writer.ToString());
    }
}
