using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.OpenGraph;

namespace VirtualEconomyIndex.Web.Tests.Seo.OpenGraph;

public sealed class OpenGraphHeadContributorTests
{
    private const string Origin = "https://virtualeconomyindex.com";

    private static OpenGraphHeadContributor CreateContributor()
    {
        var options = Options.Create(new SeoOptions { PublicOrigin = Origin });
        var provider = new ServiceCollection()
            .AddLogging()
            .AddLocalization(localization => localization.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
            .BuildServiceProvider();
        var localizer = provider.GetRequiredService<IStringLocalizer<OpenGraphHeadContributor>>();
        return new OpenGraphHeadContributor(new AbsoluteUrlBuilder(options), options, localizer);
    }

    private static string RenderOpenGraph(PageMetadata metadata, string requestPath = "/")
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = requestPath;
        var output = new HtmlContentBuilder();
        CreateContributor().Contribute(metadata, httpContext, output);
        return Write(output);
    }

    private static string RenderCore(PageMetadata metadata)
    {
        var options = Options.Create(new SeoOptions { PublicOrigin = Origin });
        var contributor = new CoreHeadContributor(new AbsoluteUrlBuilder(options), new RobotsDirectiveResolver(), options);
        var output = new HtmlContentBuilder();
        contributor.Contribute(metadata, new DefaultHttpContext(), output);
        return Write(output);
    }

    private static string Write(HtmlContentBuilder output)
    {
        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    private static int CountMetaTags(string html) => Regex.Count(html, "<meta ");

    private static PageMetadata WebsitePage() => new()
    {
        Title = "Rifles - Virtual Economy Index",
        Description = "Rifle prices.",
        CanonicalPath = "/cs2/rifles/",
        IndexState = IndexState.Indexable,
    };

    [Fact]
    public void The_order_is_200_after_the_core_head()
    {
        Assert.Equal(200, CreateContributor().Order);
    }

    [Fact]
    public void A_website_page_emits_eleven_tags_with_the_default_social_image()
    {
        var html = RenderOpenGraph(WebsitePage());

        Assert.Equal(11, CountMetaTags(html));
        Assert.Contains("<meta property=\"og:site_name\" content=\"Virtual Economy Index\">", html);
        Assert.Contains("<meta property=\"og:type\" content=\"website\">", html);
        Assert.Contains("<meta property=\"og:title\" content=\"Rifles\">", html);
        Assert.Contains("<meta property=\"og:description\" content=\"Rifle prices.\">", html);
        Assert.Contains("<meta property=\"og:url\" content=\"https://virtualeconomyindex.com/cs2/rifles/\">", html);
        Assert.Contains("<meta property=\"og:image\" content=\"https://virtualeconomyindex.com/images/social-default.png\">", html);
        Assert.Contains("<meta property=\"og:image:width\" content=\"1200\">", html);
        Assert.Contains("<meta property=\"og:image:height\" content=\"630\">", html);
        Assert.Contains("<meta property=\"og:image:alt\" content=\"Virtual Economy Index\">", html);
        Assert.Contains("<meta property=\"og:locale\" content=\"en_US\">", html);
        Assert.Contains("<meta name=\"twitter:card\" content=\"summary_large_image\">", html);
        Assert.DoesNotContain("article:", html, StringComparison.Ordinal);
    }

    [Fact]
    public void An_article_page_adds_the_three_article_tags()
    {
        var metadata = WebsitePage();
        metadata.OpenGraph.Type = "article";
        metadata.OpenGraph.PublishedAtUtc = new DateTime(2026, 12, 1, 9, 30, 0, DateTimeKind.Utc);
        metadata.OpenGraph.ModifiedAtUtc = new DateTime(2026, 12, 2, 18, 5, 9, DateTimeKind.Utc);
        metadata.OpenGraph.AuthorPath = "/authors/jane-doe/";

        var html = RenderOpenGraph(metadata);

        Assert.Equal(14, CountMetaTags(html));
        Assert.Contains("<meta property=\"og:type\" content=\"article\">", html);
        Assert.Contains("<meta property=\"article:published_time\" content=\"2026-12-01T09:30:00Z\">", html);
        Assert.Contains("<meta property=\"article:modified_time\" content=\"2026-12-02T18:05:09Z\">", html);
        Assert.Contains("<meta property=\"article:author\" content=\"https://virtualeconomyindex.com/authors/jane-doe/\">", html);
    }

    [Fact]
    public void An_article_without_dates_or_author_omits_those_three_tags()
    {
        var metadata = WebsitePage();
        metadata.OpenGraph.Type = "article";

        var html = RenderOpenGraph(metadata);

        Assert.Equal(11, CountMetaTags(html));
        Assert.DoesNotContain("article:", html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_brand_suffix_is_removed_from_og_title_only_at_the_end()
    {
        var html = RenderOpenGraph(new PageMetadata { Title = "Virtual Economy Index - Home", CanonicalPath = "/" });
        Assert.Contains("<meta property=\"og:title\" content=\"Virtual Economy Index - Home\">", html);
        Assert.Contains("<meta property=\"og:title\" content=\"Virtual Economy Index\">", RenderOpenGraph(new PageMetadata { Title = "Virtual Economy Index - Virtual Economy Index", CanonicalPath = "/" }));
    }

    [Fact]
    public void The_page_supplied_image_and_its_alternative_text_replace_the_defaults()
    {
        var metadata = WebsitePage();
        metadata.OpenGraph.ImagePath = "/images/cards/rifles.png";
        metadata.OpenGraph.ImageAlternativeText = "Rifle price chart";

        var html = RenderOpenGraph(metadata);

        Assert.Contains("<meta property=\"og:image\" content=\"https://virtualeconomyindex.com/images/cards/rifles.png\">", html);
        Assert.Contains("<meta property=\"og:image:alt\" content=\"Rifle price chart\">", html);
    }

    [Fact]
    public void The_description_is_omitted_when_empty()
    {
        var metadata = WebsitePage();
        metadata.Description = string.Empty;

        var html = RenderOpenGraph(metadata);

        Assert.Equal(10, CountMetaTags(html));
        Assert.DoesNotContain("og:description", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Values_are_attribute_encoded()
    {
        var html = RenderOpenGraph(new PageMetadata
        {
            Title = "Say \"hi\" & <b>",
            Description = "A \"quoted\" <tag> & more",
            CanonicalPath = "/a/",
        });

        Assert.Contains("<meta property=\"og:title\" content=\"Say &quot;hi&quot; &amp; &lt;b&gt;\">", html);
        Assert.Contains("<meta property=\"og:description\" content=\"A &quot;quoted&quot; &lt;tag&gt; &amp; more\">", html);
        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void og_url_equals_the_canonical_link_of_the_core_head()
    {
        var metadata = new PageMetadata { Title = "Rifles", CanonicalPath = "/cs2/rifles/?page=2", IndexState = IndexState.Indexable };

        var canonical = Regex.Match(RenderCore(metadata), "<link rel=\"canonical\" href=\"([^\"]+)\">").Groups[1].Value;
        var ogUrl = Regex.Match(RenderOpenGraph(metadata), "<meta property=\"og:url\" content=\"([^\"]+)\">").Groups[1].Value;

        Assert.Equal("https://virtualeconomyindex.com/cs2/rifles/?page=2", canonical);
        Assert.Equal(canonical, ogUrl);
    }

    [Fact]
    public void og_url_uses_the_lower_cased_request_path_when_no_canonical_path_is_set()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/CS2/Rifles/";
        var output = new HtmlContentBuilder();

        CreateContributor().Contribute(new PageMetadata { Title = "Rifles" }, httpContext, output);

        Assert.Contains("<meta property=\"og:url\" content=\"https://virtualeconomyindex.com/cs2/rifles/\">", Write(output));
    }
}
