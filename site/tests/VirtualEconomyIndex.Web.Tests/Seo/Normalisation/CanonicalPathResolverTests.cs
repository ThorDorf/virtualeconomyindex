using VirtualEconomyIndex.Web.Seo.Normalisation;

namespace VirtualEconomyIndex.Web.Tests.Seo.Normalisation;

public sealed class CanonicalPathResolverTests
{
    private readonly CanonicalPathResolver resolver = new();

    [Theory]
    [InlineData("/CS2/Items/AK-47-Redline", "", "/cs2/items/ak-47-redline/", "")]
    [InlineData("/cs2/rifles", "", "/cs2/rifles/", "")]
    [InlineData("/cs2/rifles/", "?page=1", "/cs2/rifles/", "")]
    [InlineData("/cs2/rifles/", "page=1", "/cs2/rifles/", "")]
    [InlineData("/cs2/rifles/", "?page=1&sort=price", "/cs2/rifles/", "?sort=price")]
    [InlineData("/cs2/rifles/", "?sort=price&page=1&window=7d", "/cs2/rifles/", "?sort=price&window=7d")]
    [InlineData("//cs2//", "", "/cs2/", "")]
    [InlineData("/CS2/Items/AK-47-Redline", "?page=1", "/cs2/items/ak-47-redline/", "")]
    public void Changed_urls_are_resolved_in_one_call(string path, string query, string expectedPath, string expectedQuery)
    {
        var result = resolver.Resolve(path, query);

        Assert.Equal(expectedPath, result.Path);
        Assert.Equal(expectedQuery, result.QueryString);
        Assert.True(result.Changed);
    }

    [Theory]
    [InlineData("/cs2/rifles/", "?page=2")]
    [InlineData("/cs2/rifles/", "?page=10")]
    [InlineData("/cs2/rifles/", "?sort=price&page=2")]
    [InlineData("/sitemap.xml", "")]
    [InlineData("/robots.txt", "")]
    [InlineData("/styles/site.3f2a.css", "")]
    [InlineData("/health/ready", "")]
    [InlineData("/api/v1/games/cs2/items", "?page=1")]
    [InlineData("/jobs/run", "?key=example&job=ExampleJob")]
    [InlineData("/jobs/run/", "?key=example")]
    [InlineData("/", "")]
    public void Canonical_urls_are_unchanged(string path, string query)
    {
        var result = resolver.Resolve(path, query);

        Assert.Equal(path, result.Path);
        Assert.Equal(query, result.QueryString);
        Assert.False(result.Changed);
    }

    [Fact]
    public void A_file_like_path_in_upper_case_is_lower_cased_without_a_trailing_slash()
    {
        var result = resolver.Resolve("/Sitemap.XML", string.Empty);

        Assert.Equal("/sitemap.xml", result.Path);
        Assert.True(result.Changed);
    }

    [Fact]
    public void A_parameter_whose_name_only_ends_in_page_is_kept()
    {
        var result = resolver.Resolve("/cs2/rifles/", "?subpage=1");

        Assert.Equal("?subpage=1", result.QueryString);
        Assert.False(result.Changed);
    }
}
