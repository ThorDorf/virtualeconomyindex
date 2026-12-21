using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;
using static VirtualEconomyIndex.Worker.Tests.Jobs.SitemapAssignmentJob.SitemapAssignmentTestSupport;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SitemapAssignmentJob;

/// <summary>ING-042 step 1 and 2: the section map and the names of search playbook section 4.6.</summary>
public sealed class SitemapFileNamerTests
{
    [Theory]
    [InlineData(PageType.Item, "cs2-items")]
    [InlineData(PageType.Variant, "cs2-variants")]
    [InlineData(PageType.Container, "cs2-cases")]
    [InlineData(PageType.Collection, "cs2-collections")]
    [InlineData(PageType.ItemList, "cs2-lists")]
    [InlineData(PageType.Movers, "cs2-movers")]
    [InlineData(PageType.Marketplace, "marketplaces")]
    [InlineData(PageType.MarketplaceComparison, "marketplaces")]
    [InlineData(PageType.Index, "indexes")]
    [InlineData(PageType.Statistics, "statistics")]
    [InlineData(PageType.Update, "cs2-updates")]
    [InlineData(PageType.Tool, "cs2-tools")]
    [InlineData(PageType.Static, "static")]
    public void EveryPageTypeMapsToItsSectionOfTheFragment(PageType pageType, string expectedBaseName)
    {
        Assert.Equal(expectedBaseName, SitemapFileNamer.BaseName(pageType, "cs2", null, null, LoadOptions()));
    }

    [Theory]
    [InlineData("Article", "learn")]
    [InlineData("GlossaryTerm", "glossary")]
    [InlineData("Methodology", "methodology")]
    [InlineData("Legal", "static")]
    [InlineData("Page", "static")]
    [InlineData("MarketplaceProfile", "static")]
    [InlineData(null, "static")]
    public void AContentPageIsSectionedByItsContentType(string? contentType, string expectedBaseName)
    {
        Assert.Equal(expectedBaseName, SitemapFileNamer.BaseName(PageType.Content, null, contentType, null, LoadOptions()));
    }

    [Fact]
    public void AGatedPageGetsTheCohortAsTwoDigits()
    {
        var options = LoadOptions();

        Assert.Equal("cs2-items-cohort-01", SitemapFileNamer.BaseName(PageType.Item, "cs2", null, 1, options));
        Assert.Equal("cs2-cases-cohort-05", SitemapFileNamer.BaseName(PageType.Container, "cs2", null, 5, options));
        Assert.Equal("mtg-items-cohort-90", SitemapFileNamer.BaseName(PageType.Item, "mtg", null, 90, options));
    }

    [Fact]
    public void CohortZeroIsWrittenAsZeroZeroAndAnUngatedPageHasNoCohortPart()
    {
        var options = LoadOptions();

        Assert.Equal("cs2-items-cohort-00", SitemapFileNamer.BaseName(PageType.Item, "cs2", null, 0, options));
        Assert.Equal("cs2-items", SitemapFileNamer.BaseName(PageType.Item, "cs2", null, null, options));
        Assert.Equal("cs2-items-cohort-00-1", SitemapFileNamer.FileName("cs2-items-cohort-00", 1));
        Assert.Equal("cs2-items-1", SitemapFileNamer.FileName("cs2-items", 1));
    }

    [Fact]
    public void ASectionThatNeedsAGameHasNoNameForAPageWithoutOne()
    {
        var options = LoadOptions();

        Assert.Null(SitemapFileNamer.BaseName(PageType.Item, null, null, 1, options));
        Assert.Equal("indexes", SitemapFileNamer.BaseName(PageType.Index, null, null, null, options));
    }

    [Fact]
    public void ANameHasNoPathAndNoXmlExtension()
    {
        var name = SitemapFileNamer.FileName(SitemapFileNamer.BaseName(PageType.Item, "cs2", null, 1, LoadOptions())!, 3);

        Assert.Equal("cs2-items-cohort-01-3", name);
        Assert.DoesNotContain('/', name);
        Assert.DoesNotContain(".xml", name, StringComparison.Ordinal);
    }

    [Fact]
    public void ANameLongerThanTheColumnIsRefused()
    {
        Assert.Throws<InvalidOperationException>(() => SitemapFileNamer.FileName(new string('a', SitemapFileNamer.MaximumFileNameLength), 1));
    }

    [Fact]
    public void TheHighestPartOfABaseNameIsFoundAndNamesOfOtherBaseNamesAreIgnored()
    {
        KeyValuePair<string, int>[] stored =
        [
            new("cs2-items-1", 10000),
            new("cs2-items-2", 7),
            new("cs2-items-cohort-01-9", 3),
            new("cs2-items-extra-4", 3),
            new("cs2-items-10", 5),
        ];

        Assert.Equal(new SitemapFileFill(10, 5), SitemapFileNamer.FindFill("cs2-items", stored));
        Assert.Equal(new SitemapFileFill(9, 3), SitemapFileNamer.FindFill("cs2-items-cohort-01", stored));
        Assert.Equal(new SitemapFileFill(0, 0), SitemapFileNamer.FindFill("cs2-cases", stored));
    }
}
