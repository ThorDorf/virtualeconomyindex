using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Seo.Head;

public sealed class RobotsDirectiveResolverTests
{
    private static readonly RobotsDirectiveResolver Resolver = new();

    private static SeoOptions Options(bool forceNoIndex = false) =>
        new() { PublicOrigin = "https://virtualeconomyindex.com", ForceNoIndex = forceNoIndex };

    [Fact]
    public void The_site_wide_switch_gives_noindex_nofollow_even_for_an_indexable_page_with_an_override()
    {
        var metadata = new PageMetadata { IndexState = IndexState.Indexable, RobotsDirectiveOverride = "index, follow" };
        Assert.Equal("noindex, nofollow", Resolver.Resolve(metadata, Options(forceNoIndex: true)));
    }

    [Fact]
    public void An_override_replaces_the_directive_of_the_index_state()
    {
        var metadata = new PageMetadata { IndexState = IndexState.Indexable, RobotsDirectiveOverride = "noindex, nofollow" };
        Assert.Equal("noindex, nofollow", Resolver.Resolve(metadata, Options()));
    }

    [Fact]
    public void An_indexable_page_is_indexable_with_large_image_previews()
    {
        var metadata = new PageMetadata { IndexState = IndexState.Indexable };
        Assert.Equal("index, follow, max-image-preview:large", Resolver.Resolve(metadata, Options()));
    }

    [Fact]
    public void A_no_index_page_gives_noindex_follow()
    {
        var metadata = new PageMetadata { IndexState = IndexState.NoIndex };
        Assert.Equal("noindex, follow", Resolver.Resolve(metadata, Options()));
    }

    [Fact]
    public void A_hidden_page_gives_noindex_follow()
    {
        var metadata = new PageMetadata { IndexState = IndexState.Hidden };
        Assert.Equal("noindex, follow", Resolver.Resolve(metadata, Options()));
    }

    [Theory]
    [InlineData(IndexState.Hidden)]
    [InlineData(IndexState.NoIndex)]
    [InlineData(IndexState.Indexable)]
    public void No_derived_directive_restricts_snippets_or_archiving(IndexState indexState)
    {
        var directive = Resolver.Resolve(new PageMetadata { IndexState = indexState }, Options());
        Assert.DoesNotContain("nosnippet", directive, StringComparison.Ordinal);
        Assert.DoesNotContain("max-snippet", directive, StringComparison.Ordinal);
        Assert.DoesNotContain("noarchive", directive, StringComparison.Ordinal);
    }
}
