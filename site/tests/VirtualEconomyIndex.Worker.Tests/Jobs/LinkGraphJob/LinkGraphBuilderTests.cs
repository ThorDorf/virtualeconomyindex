using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.LinkGraphJob;

public sealed class LinkGraphBuilderTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 1, 30, 0, DateTimeKind.Utc);

    private static LinkGraphResult Build(LinkGraphBuilder builder, string[] sitemapPaths, int minimumInboundLinks = 1, int maximumClickDepth = 2) =>
        builder.Build(new DateOnly(2027, 1, 1), Now, 3, sitemapPaths, minimumInboundLinks, maximumClickDepth);

    [Fact]
    public void ServedPagesCountAsInboundButHiddenPagesAndThePageItselfDoNot()
    {
        var builder = new LinkGraphBuilder(
            [new(1, "/", IndexState.Indexable), new(2, "/no-index/", IndexState.NoIndex), new(3, "/target/", IndexState.Indexable), new(4, "/hidden/", IndexState.Hidden)],
            new HashSet<string>(),
            new Dictionary<string, int> { ["/hub/"] = -1 });
        foreach (var source in new[] { 1, 2, 3, 4, -1 })
        {
            builder.AddLink(source, "/target/", InternalLinkTargetStatus.NotFound);
        }

        var measures = Build(builder, []).Measures.ToDictionary(measure => measure.PageIdentifier);

        Assert.Equal(3, measures[3].InboundLinkCount);
        Assert.Equal((byte)1, measures[3].ClickDepth);
        Assert.Equal(0, measures[2].InboundLinkCount);
        Assert.Null(measures[2].ClickDepth);
    }

    [Fact]
    public void ClickDepthPassesThroughPagesWithoutARow()
    {
        var builder = new LinkGraphBuilder(
            [new(1, "/item/", IndexState.Indexable)],
            new HashSet<string>(),
            new Dictionary<string, int> { ["/"] = -1, ["/hub/"] = -2 });
        builder.AddLink(-1, "/hub/", InternalLinkTargetStatus.Available);
        builder.AddLink(-2, "/item/", InternalLinkTargetStatus.NotFound);

        Assert.Equal((byte)2, Assert.Single(Build(builder, []).Measures).ClickDepth);
    }

    [Fact]
    public void TheReportPassesOnlyWhenEveryCountIsZero()
    {
        LinkGraphBuilder Create()
        {
            var builder = new LinkGraphBuilder(
                [new(1, "/", IndexState.Indexable), new(2, "/a/", IndexState.Indexable)],
                new HashSet<string> { "/old/" },
                new Dictionary<string, int>());
            builder.AddLink(1, "/a/", InternalLinkTargetStatus.NotFound);
            builder.AddLink(2, "/", InternalLinkTargetStatus.NotFound);
            builder.AddLink(2, "/tool/", InternalLinkTargetStatus.Available);
            return builder;
        }

        Assert.True(Build(Create(), ["/", "/a/", "/tool/"]).Report.PassesCheck);

        var unlinked = Build(Create(), ["/", "/orphan/"]).Report;
        Assert.Equal(1, unlinked.UnlinkedSitemapUrlCount);
        Assert.False(unlinked.PassesCheck);

        var withRedirect = Create();
        withRedirect.AddLink(1, "/old/", InternalLinkTargetStatus.NotFound);
        var redirect = Build(withRedirect, []).Report;
        Assert.Equal(1, redirect.LinksToRedirectsCount);
        Assert.Equal(0, redirect.LinksToMissingPagesCount);
        Assert.False(redirect.PassesCheck);
    }
}
