using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Seo.Head;

public sealed class CoreHeadContributorTests
{
    private static readonly string[] OrderedFragments = ["<title>", "name=\"description\"", "rel=\"canonical\"", "name=\"robots\""];

    private static string Render(PageMetadata metadata, string requestPath = "/")
    {
        var options = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });
        var contributor = new CoreHeadContributor(new AbsoluteUrlBuilder(options), new RobotsDirectiveResolver(), options);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = requestPath;
        var output = new HtmlContentBuilder();
        contributor.Contribute(metadata, httpContext, output);
        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }

    [Fact]
    public void The_canonical_is_absolute_lower_case_and_ends_with_a_slash()
    {
        var html = Render(new PageMetadata { Title = "Rifles", CanonicalPath = "/cs2/rifles/" });
        Assert.Contains("<link rel=\"canonical\" href=\"https://virtualeconomyindex.com/cs2/rifles/\">", html);
    }

    [Fact]
    public void A_canonical_path_with_the_page_parameter_keeps_it()
    {
        var html = Render(new PageMetadata { Title = "Rifles", CanonicalPath = "/cs2/rifles/?page=2" });
        Assert.Contains("href=\"https://virtualeconomyindex.com/cs2/rifles/?page=2\"", html);
    }

    [Fact]
    public void An_empty_canonical_path_uses_the_lower_cased_request_path_without_the_query()
    {
        var options = Options.Create(new SeoOptions { PublicOrigin = "https://virtualeconomyindex.com" });
        var contributor = new CoreHeadContributor(new AbsoluteUrlBuilder(options), new RobotsDirectiveResolver(), options);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/CS2/Rifles/";
        httpContext.Request.QueryString = new QueryString("?sort=price");
        var output = new HtmlContentBuilder();
        contributor.Contribute(new PageMetadata { Title = "Rifles" }, httpContext, output);
        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        Assert.Contains("href=\"https://virtualeconomyindex.com/cs2/rifles/\"", writer.ToString());
    }

    [Fact]
    public void A_title_containing_a_less_than_sign_is_encoded()
    {
        var html = Render(new PageMetadata { Title = "A <b> & C", CanonicalPath = "/a/" });
        Assert.Contains("<title>A &lt;b&gt; &amp; C</title>", html);
        Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_canonical_of_a_no_index_page_is_still_its_own_path()
    {
        var html = Render(new PageMetadata { Title = "Variant", CanonicalPath = "/cs2/items/x/", IndexState = IndexState.NoIndex });
        Assert.Contains("href=\"https://virtualeconomyindex.com/cs2/items/x/\"", html);
        Assert.Contains("<meta name=\"robots\" content=\"noindex, follow\">", html);
    }

    [Fact]
    public void The_description_is_encoded_and_omitted_when_empty()
    {
        Assert.DoesNotContain("name=\"description\"", Render(new PageMetadata { Title = "T", CanonicalPath = "/a/" }));
        var html = Render(new PageMetadata { Title = "T", Description = "Say \"hi\"", CanonicalPath = "/a/" });
        Assert.Contains("<meta name=\"description\" content=\"Say &quot;hi&quot;\">", html);
    }

    [Fact]
    public void The_elements_are_written_in_the_specified_order()
    {
        var html = Render(new PageMetadata { Title = "T", Description = "D", CanonicalPath = "/a/", IndexState = IndexState.Indexable });
        var positions = OrderedFragments
            .Select(fragment => html.IndexOf(fragment, StringComparison.Ordinal)).ToArray();
        Assert.All(positions, position => Assert.True(position >= 0));
        Assert.Equal(positions.OrderBy(position => position), positions);
    }
}
