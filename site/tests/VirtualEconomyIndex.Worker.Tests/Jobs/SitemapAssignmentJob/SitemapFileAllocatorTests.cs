using VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SitemapAssignmentJob;

/// <summary>ING-042 step 2: a file is filled up to the maximum, then the next part starts (SEO-5).</summary>
public sealed class SitemapFileAllocatorTests
{
    private static readonly string[] Interleaved = ["a", "b", "a", "b", "a"];

    [Fact]
    public void TenThousandAndOnePagesOfOneSectionAndCohortGiveParts1And2()
    {
        var allocator = new SitemapFileAllocator(10000);
        allocator.Load("cs2-items-cohort-01", new SitemapFileFill(0, 0));

        var names = Enumerable.Range(0, 10001).Select(_ => allocator.Next("cs2-items-cohort-01")).ToList();

        Assert.Equal(10000, names.Count(name => name == "cs2-items-cohort-01-1"));
        Assert.Equal(["cs2-items-cohort-01-2"], names.Where(name => name != "cs2-items-cohort-01-1"));
    }

    [Fact]
    public void ThePartThatHoldsRoomIsFilledBeforeANewOneStarts()
    {
        var allocator = new SitemapFileAllocator(3);
        allocator.Load("cs2-items", new SitemapFileFill(4, 2));

        Assert.Equal(["cs2-items-4", "cs2-items-5", "cs2-items-5", "cs2-items-5", "cs2-items-6"], Enumerable.Range(0, 5).Select(_ => allocator.Next("cs2-items")));
    }

    [Fact]
    public void AFullHighestPartStartsTheNextOne()
    {
        var allocator = new SitemapFileAllocator(3);
        allocator.Load("static", new SitemapFileFill(1, 3));

        Assert.Equal("static-2", allocator.Next("static"));
    }

    [Fact]
    public void ABaseNameWhoseFillWasNotLoadedIsRefused()
    {
        var allocator = new SitemapFileAllocator(3);

        Assert.False(allocator.IsLoaded("static"));
        Assert.Throws<InvalidOperationException>(() => allocator.Next("static"));
    }

    [Fact]
    public void EachBaseNameCountsItsOwnPages()
    {
        var allocator = new SitemapFileAllocator(2);
        allocator.Load("a", new SitemapFileFill(0, 0));
        allocator.Load("b", new SitemapFileFill(0, 0));

        Assert.Equal(["a-1", "b-1", "a-1", "b-1", "a-2"], Interleaved.Select(allocator.Next));
    }
}
