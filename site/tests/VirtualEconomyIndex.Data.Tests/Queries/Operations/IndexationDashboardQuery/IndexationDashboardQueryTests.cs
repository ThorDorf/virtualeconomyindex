using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Operations;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Operations;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexationDashboardQueryTests : IAsyncLifetime
{
    private const int MaximumStatementCount = 5;

    private static readonly short[] ExpectedStatusCodes = [200, 404];
    private static readonly string[] ExpectedCrawlerNames = ["Bingbot", "Googlebot"];
    private static readonly short[] ExpectedCohortNumbers = [1, 2, 3, 4, 5];

    private static readonly int[] ExpectedSizeLimits = [300, 1500, 5000, 10000, 20000];

    private readonly DatabaseFixture fixture;

    public IndexationDashboardQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task CohortsAreInOrderAndOnlyCohortOneHasACheck()
    {
        var dashboard = await ReadAsync();

        // Numbers from 90 on are cohorts of one game each and grow with the games.
        var numbers = dashboard.Cohorts.Select(cohort => cohort.CohortNumber).ToArray();
        Assert.Equal(numbers.Order(), numbers);
        Assert.Equal(ExpectedCohortNumbers, numbers.Where(number => number < 90));
        Assert.Equal(ExpectedSizeLimits, dashboard.Cohorts.Where(cohort => cohort.CohortNumber < 90).Select(cohort => cohort.SizeLimit).ToArray());

        var first = dashboard.Cohorts[0];
        Assert.Equal(ReleaseCohortStatus.Open, first.Status);
        Assert.NotNull(first.OpenedAtUtc);
        Assert.NotNull(first.NewestCheck);
        Assert.Equal(IndexationCheckDecision.Hold, first.NewestCheck.Decision);
        Assert.Equal(first.CohortNumber, first.NewestCheck.CohortIdentifier);
        Assert.Equal(IndexationCheckSourceName.UrlInspection, first.NewestCheck.SourceName);
        Assert.All(dashboard.Cohorts.Skip(1), cohort => Assert.Null(cohort.NewestCheck));
    }

    [Fact]
    public async Task NewestCheckIsTheOneWithTheLatestCheckDate()
    {
        await using (var provider = CreateProvider())
        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            var existing = await context.Set<IndexationCheck>()
                .AsNoTracking()
                .Select(check => new { check.CreatedAtUtc, check.CohortIdentifier, check.CheckDate.Year, check.CheckDate.Month, check.CheckDate.Day })
                .SingleAsync();
            context.Set<IndexationCheck>().Add(new IndexationCheck
            {
                CreatedAtUtc = existing.CreatedAtUtc,
                CohortIdentifier = existing.CohortIdentifier,
                CheckDate = new DateOnly(existing.Year, existing.Month, existing.Day).AddDays(-7),
                SourceName = IndexationCheckSourceName.ManualEntry,
                CohortAgeDays = 7,
                Decision = IndexationCheckDecision.Stall,
            });
            await context.SaveChangesAsync();
        }

        var dashboard = await ReadAsync();

        Assert.Equal(IndexationCheckDecision.Hold, dashboard.Cohorts[0].NewestCheck!.Decision);
    }

    [Fact]
    public async Task NewestLinkGraphReportPasses()
    {
        var dashboard = await ReadAsync();

        Assert.NotNull(dashboard.NewestLinkGraphReport);
        Assert.True(dashboard.NewestLinkGraphReport.PassesCheck);
        Assert.Equal(new DateOnly(2026, 12, 31), dashboard.NewestLinkGraphReport.ReportDate);
    }

    [Fact]
    public async Task CrawlerHitsHaveSevenDayCountsNotAboveThirtyDayCounts()
    {
        var dashboard = await ReadAsync();

        var crawlerNames = dashboard.CrawlerHits.Select(hits => hits.CrawlerName).Distinct().Order().ToArray();
        Assert.Equal(ExpectedCrawlerNames, crawlerNames);
        Assert.Equal(4, dashboard.CrawlerHits.Count);
        Assert.Equal(ExpectedStatusCodes, dashboard.CrawlerHits.Where(hits => hits.CrawlerName == "Googlebot").Select(hits => hits.StatusCode).ToArray());
        Assert.All(dashboard.CrawlerHits, hits =>
        {
            Assert.True(hits.RequestCountLast7Days > 0);
            Assert.True(hits.RequestCountLast7Days <= hits.RequestCountLast30Days);
        });
    }

    [Fact]
    public async Task CrawledShareIsBetweenZeroAndOne()
    {
        var dashboard = await ReadAsync();

        Assert.True(dashboard.IndexablePageCount > 0);
        Assert.True(dashboard.IndexablePagesCrawledIn30Days <= dashboard.IndexablePageCount);
        Assert.NotNull(dashboard.CrawledShare);
        Assert.InRange(dashboard.CrawledShare.Value, 0m, 1m);
    }

    [Fact]
    public async Task CrawledShareCountsIndexablePagesCrawledWithinThirtyDays()
    {
        await using (var provider = CreateProvider())
        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            var indexable = await context.Set<PageIndexState>().Where(state => state.State == IndexState.Indexable).OrderBy(state => state.Identifier).ToListAsync();
            Assert.True(indexable.Count >= 3);
            indexable[0].LastCrawledAtUtc = DatabaseFixture.SampleNowUtc.AddDays(-1);
            indexable[1].LastCrawledAtUtc = DatabaseFixture.SampleNowUtc.AddDays(-29);
            indexable[2].LastCrawledAtUtc = DatabaseFixture.SampleNowUtc.AddDays(-31);
            await context.SaveChangesAsync();
        }

        var dashboard = await ReadAsync();

        Assert.Equal(2, dashboard.IndexablePagesCrawledIn30Days);
        Assert.Equal(Math.Round(2m / dashboard.IndexablePageCount, 4, MidpointRounding.AwayFromZero), dashboard.CrawledShare);
    }

    [Fact]
    public async Task DashboardWithoutAnyRowsIsEmptyNotNull()
    {
        await using (var provider = CreateProvider())
        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Set<IndexationCheck>().ExecuteDeleteAsync();
            await context.Set<LinkGraphReport>().ExecuteDeleteAsync();
            await context.Set<CrawlerHitsDaily>().ExecuteDeleteAsync();
            await context.Set<PageIndexState>().ExecuteUpdateAsync(setters => setters.SetProperty(state => state.State, IndexState.NoIndex));
        }

        var dashboard = await ReadAsync();

        Assert.NotNull(dashboard);
        Assert.All(dashboard.Cohorts, cohort => Assert.Null(cohort.NewestCheck));
        Assert.Null(dashboard.NewestLinkGraphReport);
        Assert.Empty(dashboard.CrawlerHits);
        Assert.Equal(0, dashboard.IndexablePageCount);
        Assert.Equal(0, dashboard.IndexablePagesCrawledIn30Days);
        Assert.Null(dashboard.CrawledShare);
    }

    [Fact]
    public async Task DashboardUsesAtMostFiveStatements()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IIndexationDashboardQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(CancellationToken.None);

        Assert.True(fixture.StatementCounter.Count <= MaximumStatementCount, $"Used {fixture.StatementCounter.Count} statements.");
    }

    [Fact]
    public async Task NewestCheckLookupUsesTheCohortAndCheckDateIndex()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM indexation_checks WHERE cohort_identifier = 1 ORDER BY check_date DESC LIMIT 1",
            "indexation_checks",
            "uq_indexation_checks_cohort_identifier_check_date");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddIndexationDashboardQuery(fixture.SampleConfiguration));

    private async Task<IndexationDashboardReadModel> ReadAsync()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IIndexationDashboardQuery>();
        return await query.GetAsync(CancellationToken.None);
    }
}
