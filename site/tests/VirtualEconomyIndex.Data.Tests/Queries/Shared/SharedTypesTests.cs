namespace VirtualEconomyIndex.Data.Queries;

public sealed class SharedTypesTests
{
    [Fact]
    public void PagedRequestComputesTheOffset()
    {
        Assert.Equal(100, new PagedRequest(3, 50).Offset);
        Assert.Equal(0, new PagedRequest(1, 500).Offset);
    }

    [Theory]
    [InlineData(0, 50)]
    [InlineData(1, 0)]
    [InlineData(1, 501)]
    [InlineData(-1, 10)]
    public void PagedRequestRejectsValuesOutOfRange(int pageNumber, int pageSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PagedRequest(pageNumber, pageSize));
    }

    [Fact]
    public void CacheTagsEqualArchitectureSectionThreePointThree()
    {
        Assert.Equal("home", CacheTags.Home);
        Assert.Equal("prices:all", CacheTags.PricesAll);
        Assert.Equal("content", CacheTags.Content);
        Assert.Equal("sitemap", CacheTags.Sitemap);
        Assert.Equal("exchange-rates", CacheTags.ExchangeRates);
        Assert.Equal("game:2", CacheTags.Game(2));
        Assert.Equal("prices:2", CacheTags.Prices(2));
        Assert.Equal("catalogue:2", CacheTags.Catalogue(2));
        Assert.Equal("item:12345", CacheTags.Item(12345));
        Assert.Equal("marketplace:4", CacheTags.Marketplace(4));
        Assert.Equal("index:5", CacheTags.Index(5));
    }
}
