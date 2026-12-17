namespace VirtualEconomyIndex.Web.Tests.Seo.StructuredData.Core;

public sealed class StructuredDataIdentifiersTests
{
    [Fact]
    public void Identifiers_are_built_from_the_public_origin()
    {
        var identifiers = StructuredDataTestSupport.CreateIdentifiers();
        Assert.Equal("https://virtualeconomyindex.com/#website", identifiers.Website);
        Assert.Equal("https://virtualeconomyindex.com/#organization", identifiers.Organization);
        Assert.Equal("https://virtualeconomyindex.com/cs2/", identifiers.ForPage("/cs2/"));
        Assert.Equal("https://virtualeconomyindex.com/cs2/#product", identifiers.ForFragment("/cs2/", "product"));
    }
}
