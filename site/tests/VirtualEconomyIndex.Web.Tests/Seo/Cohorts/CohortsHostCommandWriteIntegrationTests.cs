using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Seo.Cohorts;

/// <summary><c>--seo-cohorts</c> with <c>--confirm</c> on the sample data set: refusal while cohort 1 is open, close, open, prune.</summary>
[Trait("Category", "Integration")]
public sealed class CohortsHostCommandWriteIntegrationTests(CohortsDatabase database) : IClassFixture<CohortsDatabase>
{
    [Fact]
    public async Task Close_then_open_then_prune_change_only_cohort_status_and_prune_columns()
    {
        var before = await ReadPagesAsync();

        var (refusedExitCode, refusedLines) = await database.RunAsync("open", "2", "--confirm");
        Assert.Equal(1, refusedExitCode);
        Assert.Contains(refusedLines, line => line.StartsWith("Refused:", StringComparison.Ordinal));

        var (closeExitCode, _) = await database.RunAsync("close", "1", "--confirm");
        Assert.Equal(0, closeExitCode);
        var (openExitCode, _) = await database.RunAsync("open", "2", "--confirm");
        Assert.Equal(0, openExitCode);

        var (_, cohortLines) = await database.RunAsync("list");
        Assert.StartsWith("1\tClosed\t", cohortLines[0], StringComparison.Ordinal);
        Assert.StartsWith("2\tOpen\t1500\t", cohortLines[1], StringComparison.Ordinal);
        Assert.Contains(cohortLines, line => line.StartsWith("90\tOpen\t5000\t", StringComparison.Ordinal));
        Assert.Matches(@"\t\d{4}-\d{2}-\d{2}$", cohortLines[1]);

        var target = before.First(page => page.State == IndexState.Indexable && page.SitemapFileName is not null && page.CohortIdentifier is not null);
        var (pruneExitCode, _) = await database.RunAsync("prune", target.UrlPath, "NotIndexedWithoutImpressions", "--confirm");
        Assert.Equal(0, pruneExitCode);

        var (secondPruneExitCode, secondPruneLines) = await database.RunAsync("prune", target.UrlPath, "NotIndexedWithoutImpressions", "--confirm");
        Assert.Equal(1, secondPruneExitCode);
        Assert.Contains(secondPruneLines, line => line.Contains("already pruned", StringComparison.Ordinal));

        await using (var scope = database.Factory.Services.CreateAsyncScope())
        {
            var sitemap = await scope.ServiceProvider.GetRequiredService<ISitemapUrlsQuery>().GetAsync(target.SitemapFileName!, CancellationToken.None);
            Assert.NotNull(sitemap);
            Assert.DoesNotContain(sitemap.Urls, url => url.Path == target.UrlPath);
        }

        var after = await ReadPagesAsync();
        var pruned = after.Single(page => page.Identifier == target.Identifier);
        Assert.Equal(IndexState.NoIndex, pruned.State);
        Assert.Equal(PruneReason.NotIndexedWithoutImpressions, pruned.PruneReason);
        Assert.NotNull(pruned.PrunedAtUtc);
        Assert.Equal(pruned.PrunedAtUtc, pruned.ContentChangedAtUtc);
        Assert.NotEqual(target.ContentChangedAtUtc, pruned.ContentChangedAtUtc);

        Assert.Equal(before.Select(page => page.CohortIdentifier), after.Select(page => page.CohortIdentifier));
        Assert.Equal(
            before.Where(page => page.Identifier != target.Identifier).Select(page => (page.Identifier, page.State, page.PrunedAtUtc)),
            after.Where(page => page.Identifier != target.Identifier).Select(page => (page.Identifier, page.State, page.PrunedAtUtc)));
    }

    private async Task<List<PageIndexState>> ReadPagesAsync()
    {
        await using var scope = database.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<PageIndexState>()
            .AsNoTracking()
            .OrderBy(page => page.Identifier)
            .ToListAsync();
    }
}
