using Microsoft.AspNetCore.Http;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

public sealed class RefererPageTypeMapperTests
{
    [Theory]
    [InlineData("/cs2/items/ak-47-redline/", RefererPageType.Item)]
    [InlineData("/cs2/items/ak-47-redline/stattrak-field-tested/", RefererPageType.Variant)]
    [InlineData("/cs2/cases/recoil-case/", RefererPageType.Container)]
    [InlineData("/cs2/collections/the-dust-2-collection/", RefererPageType.Collection)]
    [InlineData("/marketplaces/skinport/", RefererPageType.Marketplace)]
    [InlineData("/marketplaces/csfloat-vs-skinport/", RefererPageType.MarketplaceComparison)]
    [InlineData("/cs2/tools/trade-up-calculator/", RefererPageType.Tool)]
    [InlineData("/", RefererPageType.Unknown)]
    [InlineData("/cs2/", RefererPageType.Unknown)]
    [InlineData("/cs2/items/", RefererPageType.Unknown)]
    [InlineData("/cs2/cases/", RefererPageType.Unknown)]
    [InlineData("/cs2/rifles/ak-47/", RefererPageType.Unknown)]
    [InlineData("/marketplaces/", RefererPageType.Unknown)]
    [InlineData("/marketplaces/items/skinport/", RefererPageType.Unknown)]
    [InlineData("/cs2/items/ak-47-redline", RefererPageType.Unknown)]
    [InlineData("/learn/how-fees-work/", RefererPageType.Unknown)]
    public void Maps_the_paths_of_decisions_section_5(string path, RefererPageType expected)
    {
        Assert.Equal(expected, RefererPageTypeMapper.MapPath(path));
    }

    [Theory]
    [InlineData("https://virtualeconomyindex.com/cs2/items/ak-47-redline/", RefererPageType.Item)]
    [InlineData("https://virtualeconomyindex.com:443/cs2/items/ak-47-redline/?sort=price", RefererPageType.Item)]
    [InlineData("http://virtualeconomyindex.com/cs2/items/ak-47-redline/", RefererPageType.Unknown)]
    [InlineData("https://other.example.test/cs2/items/ak-47-redline/", RefererPageType.Unknown)]
    [InlineData("https://virtualeconomyindex.com:8443/cs2/items/ak-47-redline/", RefererPageType.Unknown)]
    [InlineData("/cs2/items/ak-47-redline/", RefererPageType.Unknown)]
    [InlineData("", RefererPageType.Unknown)]
    [InlineData(null, RefererPageType.Unknown)]
    public void Reads_only_a_same_origin_referer(string? referer, RefererPageType expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("virtualeconomyindex.com");

        Assert.Equal(expected, RefererPageTypeMapper.Map(referer, context.Request));
    }
}
