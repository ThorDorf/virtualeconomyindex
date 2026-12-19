using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Operations;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Operations;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class LinkGraphProblemsQueryTests
{
    private const string BelowMinimumStatement =
        "SELECT url_path FROM page_index_states WHERE state = 'Indexable' AND inbound_link_count < 5";

    private readonly DatabaseFixture fixture;

    public LinkGraphProblemsQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task BelowMinimumInboundLinksReturnsTheOnePageWithTwoLinks()
    {
        var result = await GetAsync(LinkGraphProblemType.BelowMinimumInboundLinks, 1);

        Assert.Equal(LinkGraphProblemType.BelowMinimumInboundLinks, result.ProblemType);
        Assert.Equal(1, result.TotalCount);
        var entry = Assert.Single(result.Entries);
        Assert.Equal(2, entry.InboundLinkCount);
        Assert.StartsWith("/", entry.UrlPath, StringComparison.Ordinal);
        Assert.NotNull(entry.PageType);
        Assert.Null(entry.TargetUrlPath);
        Assert.Null(entry.TargetStatus);
        Assert.Null(entry.LinkCount);
    }

    [Fact]
    public async Task BeyondMaximumClickDepthReturnsTheOnePageWithDepthFive()
    {
        var result = await GetAsync(LinkGraphProblemType.BeyondMaximumClickDepth, 1);

        Assert.Equal(1, result.TotalCount);
        var entry = Assert.Single(result.Entries);
        Assert.Equal((byte)5, entry.ClickDepth);
        Assert.NotNull(entry.InboundLinkCount);
    }

    [Theory]
    [InlineData(LinkGraphProblemType.LinksToHiddenPages, InternalLinkTargetStatus.Hidden)]
    [InlineData(LinkGraphProblemType.LinksToRedirects, InternalLinkTargetStatus.Redirect)]
    [InlineData(LinkGraphProblemType.LinksToMissingPages, InternalLinkTargetStatus.NotFound)]
    public async Task EachLinkProblemReturnsExactlyOneSeededLink(LinkGraphProblemType problemType, InternalLinkTargetStatus targetStatus)
    {
        var result = await GetAsync(problemType, 1);

        Assert.Equal(1, result.TotalCount);
        var entry = Assert.Single(result.Entries);
        Assert.Equal(targetStatus, entry.TargetStatus);
        Assert.Equal(1, entry.LinkCount);
        Assert.StartsWith("/", entry.UrlPath, StringComparison.Ordinal);
        Assert.StartsWith("/", entry.TargetUrlPath, StringComparison.Ordinal);
        Assert.Null(entry.PageType);
        Assert.Null(entry.InboundLinkCount);
        Assert.Null(entry.ClickDepth);
    }

    [Theory]
    [InlineData(LinkGraphProblemType.BelowMinimumInboundLinks)]
    [InlineData(LinkGraphProblemType.BeyondMaximumClickDepth)]
    [InlineData(LinkGraphProblemType.LinksToHiddenPages)]
    [InlineData(LinkGraphProblemType.LinksToRedirects)]
    [InlineData(LinkGraphProblemType.LinksToMissingPages)]
    public async Task SecondPageIsEmptyButKeepsTheTotal(LinkGraphProblemType problemType)
    {
        var result = await GetAsync(problemType, 2);

        Assert.NotNull(result);
        Assert.Empty(result.Entries);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task UnreachablePageCountsAsBeyondTheMaximumClickDepth()
    {
        try
        {
            await using (var provider = CreateProvider())
            await using (var scope = provider.CreateAsyncScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
                var page = await context.Set<PageIndexState>()
                    .FirstAsync(state => state.State == IndexState.Indexable && state.ClickDepth == 2);
                page.ClickDepth = null;
                await context.SaveChangesAsync();
            }

            var result = await GetAsync(LinkGraphProblemType.BeyondMaximumClickDepth, 1, 10);

            Assert.Equal(2, result.TotalCount);
            Assert.Contains(result.Entries, entry => entry.ClickDepth is null);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Theory]
    [InlineData(LinkGraphProblemType.BelowMinimumInboundLinks)]
    [InlineData(LinkGraphProblemType.LinksToMissingPages)]
    public async Task UsesAtMostTwoStatements(LinkGraphProblemType problemType)
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ILinkGraphProblemsQuery>();
        fixture.StatementCounter.Reset();

        await query.GetAsync(problemType, new PagedRequest(1, 50), CancellationToken.None);

        Assert.True(fixture.StatementCounter.Count <= 2, $"Expected at most 2 statements, ran {fixture.StatementCounter.Count}.");
    }

    [Fact]
    public async Task StatementUsesTheStateAndSitemapFileIndex()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            BelowMinimumStatement,
            "page_index_states",
            "ix_page_index_states_state_sitemap_file_name");
    }

    private async Task<LinkGraphProblemsReadModel> GetAsync(LinkGraphProblemType problemType, int pageNumber, int pageSize = 1)
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<ILinkGraphProblemsQuery>();
        return await query.GetAsync(problemType, new PagedRequest(pageNumber, pageSize), CancellationToken.None);
    }

    private ServiceProvider CreateProvider()
    {
        return fixture.CreateServiceProvider(services => services.AddLinkGraphProblemsQuery(fixture.SampleConfiguration));
    }
}
