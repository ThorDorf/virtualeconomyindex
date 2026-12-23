using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Features.Affiliates.Disclosure;
using VirtualEconomyIndex.Web.Features.Affiliates.Featured;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Featured;

/// <summary>The two tag helpers and the options in the real host without a database, with invented marketplaces.</summary>
public sealed class FeaturedMarketplaceTests
{
    private const string Label = "Featured marketplace - Sponsored";

    private static HostingWebApplicationFactory CreateHost(int partnerCount, params (string Key, string Value)[] additional)
    {
        var settings = new Dictionary<string, string?> { ["Affiliates:Featured:Enabled"] = "true" };
        string[] names = ["Alpha", "Beta", "Gamma", "Delta"];
        foreach (var (name, position) in names.Select((name, position) => (name, position)))
        {
            var slug = name.ToLowerInvariant();
            settings[$"Marketplaces:{name}:Name"] = name + " & Market";
            settings[$"Marketplaces:{name}:Slug"] = slug;
            settings[$"Marketplaces:{name}:WebsiteUrl"] = $"https://www.{slug}.example.test/";
            if (position < partnerCount)
            {
                settings[$"Affiliates:Featured:Partners:{position}:MarketplaceSlug"] = slug;
                settings[$"Affiliates:Featured:Partners:{position}:CopyResourceKey"] = "DefaultCopy";
                settings[$"Affiliates:Featured:Partners:{position}:StartsOn"] = "2020-01-01";
                settings[$"Affiliates:Featured:Partners:{position}:EndsOn"] = "2999-12-31";
            }
        }

        foreach (var (key, value) in additional)
        {
            settings[key] = value;
        }

        return new HostingWebApplicationFactory(additionalSettings: settings);
    }

    private static async Task<string> RenderAsync<TTagHelper>(HostingWebApplicationFactory factory, Action<TTagHelper, ViewContext> configure, params object[] services)
        where TTagHelper : TagHelper
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var viewContext = new ViewContext
        {
            HttpContext = httpContext,
            RouteData = new RouteData(),
            ActionDescriptor = new ActionDescriptor(),
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
            TempData = new TempDataDictionary(httpContext, scope.ServiceProvider.GetRequiredService<ITempDataProvider>()),
            Writer = TextWriter.Null,
            FormContext = new FormContext(),
        };
        var helper = ActivatorUtilities.CreateInstance<TTagHelper>(scope.ServiceProvider, services);
        configure(helper, viewContext);
        var output = new TagHelperOutput("sample", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        await helper.ProcessAsync(new TagHelperContext([], new Dictionary<object, object>(), "sample"), output);
        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    private static Task<string> RenderModuleAsync(HostingWebApplicationFactory factory, FixedComparisonQuery query) =>
        RenderAsync<FeaturedMarketplaceTagHelper>(
            factory,
            (helper, viewContext) =>
            {
                helper.ViewContext = viewContext;
                helper.VariantIdentifier = 7;
                helper.ItemSlug = "sample-item";
                helper.VariantSlug = "sample-variant";
            },
            query);

    private static Task<string> RenderStripAsync(HostingWebApplicationFactory factory) =>
        RenderAsync<FeaturedPartnersStripTagHelper>(factory, (helper, viewContext) => helper.ViewContext = viewContext);

    private static IElement ParseSection(string html)
    {
        var body = new HtmlParser().ParseDocument(html).Body!;
        var section = Assert.Single(body.Children);
        Assert.Equal("SECTION", section.TagName);
        return section;
    }

    [Fact]
    public async Task The_module_shows_the_label_the_copy_the_price_and_a_sponsored_link()
    {
        using var factory = CreateHost(1);

        var section = ParseSection(await RenderModuleAsync(factory, new FixedComparisonQuery("alpha", 12.34m)));

        var paragraphs = section.QuerySelectorAll("p").Select(paragraph => paragraph.TextContent.Trim()).ToList();
        Assert.Equal([Label, "Alpha & Market", "One of the marketplaces whose prices we compare."], paragraphs.Take(3));
        Assert.Equal("12.34", section.QuerySelector("data.price-display__value")?.GetAttribute("value"));
        var link = Assert.Single(section.QuerySelectorAll("a"));
        Assert.Equal("/go/alpha/?item=sample-item&variant=sample-variant&placement=FeaturedModule", link.GetAttribute("href"));
        Assert.Equal("sponsored nofollow noopener", link.GetAttribute("rel"));
        Assert.Contains("button--secondary", link.ClassList);
        Assert.Equal("Visit Alpha & Market (opens in a new tab)", link.TextContent);
        Assert.Empty(section.QuerySelectorAll("table, tr, td"));
    }

    [Fact]
    public async Task The_price_is_left_out_when_the_partner_has_none()
    {
        using var factory = CreateHost(1);

        foreach (var query in new[] { new FixedComparisonQuery("beta", 12.34m), new FixedComparisonQuery("alpha", null) })
        {
            var section = ParseSection(await RenderModuleAsync(factory, query));

            Assert.Null(section.QuerySelector(".price-display"));
            Assert.DoesNotContain("Current price", section.TextContent, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task The_strip_labels_every_partner_and_the_disclosure_knows_them()
    {
        using var factory = CreateHost(3);

        var body = new HtmlParser().ParseDocument(await RenderStripAsync(factory)).Body!;

        Assert.Equal(3, body.Children.Length);
        Assert.All(body.Children, section => Assert.Equal(Label, section.QuerySelector("p")!.TextContent));
        Assert.Equal(
            ["/go/alpha/?placement=FeaturedModule", "/go/beta/?placement=FeaturedModule", "/go/gamma/?placement=FeaturedModule"],
            body.QuerySelectorAll("a").Select(link => link.GetAttribute("href")).Order());
        Assert.True(Assert.Single(factory.Services.GetServices<IFeaturedPartnerSource>()).IsFeaturedPartner("beta"));
    }

    [Fact]
    public async Task With_the_default_configuration_nothing_is_rendered_or_read()
    {
        using var factory = new HostingWebApplicationFactory();
        var query = new FixedComparisonQuery("alpha", 12.34m);

        Assert.Empty(await RenderModuleAsync(factory, query));
        Assert.Empty(await RenderStripAsync(factory));
        Assert.Equal(0, query.Calls);

        var options = factory.Services.GetRequiredService<IOptions<FeaturedMarketplaceOptions>>().Value;
        Assert.False(options.Enabled);
        Assert.Empty(options.Partners);
    }

    [Theory]
    [InlineData(4, "Affiliates:Featured:Enabled", "true", "at most 3")]
    [InlineData(1, "Advertising:BlockedAdvertiserDomains:alpha.example.test", "true", "BlockedAdvertiserDomains")]
    [InlineData(1, "Affiliates:Featured:Partners:0:MarketplaceSlug", "missing", "no configured marketplace")]
    [InlineData(1, "Affiliates:Featured:Partners:0:CopyResourceKey", "Missing", "has no text")]
    [InlineData(1, "Affiliates:Featured:Partners:0:EndsOn", "2019-12-31", "EndsOn")]
    [InlineData(2, "Affiliates:Featured:Partners:1:MarketplaceSlug", "alpha", "twice")]
    public void A_wrong_partner_list_stops_the_start(int partnerCount, string key, string value, string expectedMessage)
    {
        using var factory = CreateHost(partnerCount, (key, value));

        var exception = Assert.Throws<OptionsValidationException>(() => factory.Services.GetRequiredService<IOptions<FeaturedMarketplaceOptions>>().Value);

        Assert.Contains(expectedMessage, Assert.Single(exception.Failures), StringComparison.Ordinal);
    }

    private sealed class FixedComparisonQuery(string marketplaceSlug, decimal? total) : IMarketplaceComparisonQuery
    {
        public int Calls { get; private set; }

        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken)
        {
            Calls++;
            PriceReadModel Price(decimal amount) => new(amount, "USD", marketplaceSlug, marketplaceSlug, DateTime.UtcNow);
            var row = new MarketplaceComparisonRowReadModel(
                1, marketplaceSlug, marketplaceSlug, marketplaceSlug, MarketplaceType.PeerToPeer, Price(10m), null,
                total is { } amount ? Price(amount) : null, null, null, null, false, null, PriceFreshness.Current);
            return Task.FromResult<MarketplaceComparisonReadModel?>(new MarketplaceComparisonReadModel(variantIdentifier, [row]));
        }
    }
}
