namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

public sealed class CrawlPageTypeClassifierTests
{
    [Theory]
    [InlineData("/", CrawlPageType.Home)]
    [InlineData("/cs2/", CrawlPageType.GameHub)]
    [InlineData("/cs2/rifles/", CrawlPageType.ItemList)]
    [InlineData("/cs2/rifles/ak-47/", CrawlPageType.ItemList)]
    [InlineData("/cs2/rifles/?page=2", CrawlPageType.ItemList)]
    [InlineData("/cs2/items/ak-47-redline/", CrawlPageType.Item)]
    [InlineData("/cs2/items/ak-47-redline/stattrak-field-tested/", CrawlPageType.Variant)]
    [InlineData("/cs2/cases/", CrawlPageType.Hub)]
    [InlineData("/cs2/cases/kilowatt-case/", CrawlPageType.Case)]
    [InlineData("/cs2/collections/the-kilowatt-collection/", CrawlPageType.Collection)]
    [InlineData("/cs2/movers/gainers/", CrawlPageType.Movers)]
    [InlineData("/cs2/updates/kilowatt-case-release/", CrawlPageType.Release)]
    [InlineData("/cs2/tools/profit-calculator/", CrawlPageType.Tool)]
    [InlineData("/cs2/all-items/", CrawlPageType.AllItems)]
    [InlineData("/marketplaces/", CrawlPageType.Hub)]
    [InlineData("/marketplaces/skinport/", CrawlPageType.Marketplace)]
    [InlineData("/marketplaces/bitskins-vs-skinport/", CrawlPageType.Comparison)]
    [InlineData("/indexes/cs2-100/", CrawlPageType.Index)]
    [InlineData("/statistics/skin-market-size/", CrawlPageType.Statistics)]
    [InlineData("/learn/what-is-float-value/", CrawlPageType.Article)]
    [InlineData("/glossary/float-value/", CrawlPageType.GlossaryTerm)]
    [InlineData("/methodology/cs2-100/", CrawlPageType.Methodology)]
    [InlineData("/about/", CrawlPageType.Company)]
    [InlineData("/authors/founder/", CrawlPageType.Company)]
    [InlineData("/legal/terms/", CrawlPageType.Legal)]
    [InlineData("/robots.txt", CrawlPageType.Other)]
    [InlineData("/search/", CrawlPageType.Other)]
    [InlineData("/play/higher-or-lower/", CrawlPageType.Other)]
    [InlineData("/cs2/items/a/b/c/", CrawlPageType.Other)]
    public void Classifies_a_path_by_the_url_scheme(string path, CrawlPageType expected)
    {
        Assert.Equal(expected, CrawlPageTypeClassifier.Classify(path));
    }
}
