using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Tests.Seo.Metadata;

public sealed class PageMetadataTests
{
    [Fact]
    public void A_new_metadata_object_is_not_indexable_page_one_with_empty_lists()
    {
        var metadata = new PageMetadata();

        Assert.Equal(IndexState.NoIndex, metadata.IndexState);
        Assert.Equal(1, metadata.PageNumber);
        Assert.Empty(metadata.Breadcrumb);
        Assert.Empty(metadata.StructuredData);
        Assert.Empty(metadata.CacheTags);
        Assert.Null(metadata.RobotsDirectiveOverride);
        Assert.Null(metadata.ContentModifiedAtUtc);
        Assert.Equal("website", metadata.OpenGraph.Type);
    }

    [Fact]
    public void Cache_tags_compare_ordinally()
    {
        var metadata = new PageMetadata();

        metadata.CacheTags.Add("item:1");
        metadata.CacheTags.Add("item:1");
        metadata.CacheTags.Add("Item:1");

        Assert.Equal(2, metadata.CacheTags.Count);
    }

    [Fact]
    public void A_public_page_model_owns_one_metadata_object()
    {
        var page = new SamplePublicPage();

        Assert.Same(page.Metadata, page.Metadata);
        Assert.Equal(IndexState.NoIndex, page.Metadata.IndexState);
    }

    private sealed class SamplePublicPage : PublicPageModel;
}
