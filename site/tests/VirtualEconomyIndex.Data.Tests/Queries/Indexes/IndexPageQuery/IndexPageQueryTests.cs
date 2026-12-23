using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Indexes.IndexPageQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IndexPageQueryTests : IClassFixture<IndexPageQueryDatabaseReset>
{
    private const string PinnedSlug = "cs2-100";
    private const int StatementBudget = 6;

    private readonly DatabaseFixture fixture;

    public IndexPageQueryTests(DatabaseFixture fixture, IndexPageQueryDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();

        Assert.NotNull(provider.GetRequiredService<IIndexPageQuery>());
    }

    [Fact]
    public async Task Cs2HundredHasTwentyConstituentsWhoseWeightsSumToOne()
    {
        var page = await GetAsync(PinnedSlug);

        Assert.NotNull(page);
        Assert.Equal(PinnedSlug, page.Index.Slug);
        Assert.Equal("cs2", page.Index.GameSlug);
        Assert.Equal(1000m, page.Index.BaseValue);
        Assert.Equal(1042.37m, page.Index.CurrentValue);
        Assert.Equal(1038.11m, page.Index.PreviousCloseValue);
        Assert.Equal(DateTimeKind.Utc, page.Index.CurrentValueAtUtc!.Value.Kind);

        Assert.Equal(20, page.Constituents.Count);
        Assert.Equal(Enumerable.Range(1, 20), page.Constituents.Select(constituent => constituent.Position));
        Assert.InRange(page.Constituents.Sum(constituent => constituent.Weight), 0.999999m, 1.000001m);
        Assert.All(page.Constituents, constituent =>
        {
            Assert.False(string.IsNullOrWhiteSpace(constituent.ItemName));
            Assert.False(string.IsNullOrWhiteSpace(constituent.ItemSlug));
            Assert.False(string.IsNullOrWhiteSpace(constituent.VariantLabel));
            Assert.False(string.IsNullOrWhiteSpace(constituent.VariantSlug));
            Assert.NotNull(constituent.ReferencePrice);
            Assert.Equal("USD", constituent.ReferencePrice.CurrencyCode);
            Assert.Null(constituent.ReferencePrice.MarketplaceSlug);
            Assert.Equal(DateTimeKind.Utc, constituent.ReferencePrice.ObservedAtUtc.Kind);
        });
    }

    [Fact]
    public async Task Cs2HundredHasStatisticsMethodologyAndOneOtherIndex()
    {
        var page = await GetAsync(PinnedSlug);

        Assert.NotNull(page);
        Assert.Equal(120, page.Statistics.DailyCloseCount);
        Assert.Equal(20, page.Statistics.ConstituentCount);
        Assert.Equal(page.Index.BaseDate, page.Statistics.LastRebalanceDate);
        Assert.NotNull(page.Statistics.ChangePercent7Days);
        Assert.NotNull(page.Statistics.ChangePercent30Days);
        Assert.Null(page.Statistics.ChangePercent1Year);
        Assert.NotNull(page.Statistics.AllTimeHighValue);
        Assert.NotNull(page.Statistics.AllTimeLowValue);
        Assert.True(page.Statistics.AllTimeHighValue >= page.Statistics.AllTimeLowValue);
        Assert.True(page.Statistics.AllTimeLowValue <= 1000m);
        Assert.NotNull(page.Statistics.AllTimeHighDate);
        Assert.NotNull(page.Statistics.AllTimeLowDate);

        Assert.NotNull(page.LastFinalClose);
        Assert.Equal(new DateOnly(2026, 12, 31), page.LastFinalClose.Date);
        Assert.Equal("/methodology/cs2-100/", page.MethodologyPath);

        var other = Assert.Single(page.OtherIndexes);
        Assert.Equal("cs2-case-index", other.Slug);
    }

    [Fact]
    public async Task IndexWithoutMethodologyPageHasNullPath()
    {
        var page = await GetAsync("cs2-case-index");

        Assert.NotNull(page);
        Assert.Null(page.MethodologyPath);
        Assert.Equal(PinnedSlug, Assert.Single(page.OtherIndexes).Slug);
    }

    [Fact]
    public async Task UnknownSlugIsNull()
    {
        Assert.Null(await GetAsync("no-such-index"));
    }

    [Fact]
    public async Task IndexThatIsNotLiveIsNullAndAbsentFromTheOthers()
    {
        await ExecuteAsync("UPDATE indexes SET status = 'Draft' WHERE slug = 'cs2-case-index'");

        try
        {
            Assert.Null(await GetAsync("cs2-case-index"));
            Assert.Equal("cs2-case-index", (await GetIncludingDraftAsync("cs2-case-index"))?.Index.Slug);
            var page = await GetAsync(PinnedSlug);
            Assert.NotNull(page);
            Assert.Empty(page.OtherIndexes);
        }
        finally
        {
            await ExecuteAsync("UPDATE indexes SET status = 'Live' WHERE slug = 'cs2-case-index'");
        }
    }

    [Fact]
    public async Task DraftMethodologyPageIsNotLinked()
    {
        await ExecuteAsync("UPDATE content_pages SET is_draft = 1 WHERE url_path = '/methodology/cs2-100/'");

        try
        {
            var page = await GetAsync(PinnedSlug);

            Assert.NotNull(page);
            Assert.Null(page.MethodologyPath);
        }
        finally
        {
            await ExecuteAsync("UPDATE content_pages SET is_draft = 0 WHERE url_path = '/methodology/cs2-100/'");
        }
    }

    [Fact]
    public async Task RunsAtMostSixStatementsAndNoneWhenCached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IIndexPageQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync(PinnedSlug, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        var second = await query.GetAsync(PinnedSlug, CancellationToken.None);

        Assert.NotNull(first);
        Assert.True(statementsOfFirstCall <= StatementBudget, $"The query ran {statementsOfFirstCall} statements.");
        Assert.NotNull(second);
        Assert.Equal(first.Index.CurrentValue, second.Index.CurrentValue);
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PlanUsesTheEffectiveToDateIndexOfIndexConstituents()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM index_constituents WHERE index_identifier = 1 AND effective_to_date IS NULL",
            "index_constituents",
            "ix_index_constituents_index_identifier_effective_to_date");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddIndexPageQuery(fixture.SampleConfiguration));

    private async Task<IndexPageReadModel?> GetAsync(string indexSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IIndexPageQuery>().GetAsync(indexSlug, CancellationToken.None);
    }

    private async Task<IndexPageReadModel?> GetIncludingDraftAsync(string indexSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IIndexPageQuery>().GetIncludingDraftAsync(indexSlug, CancellationToken.None);
    }

    private async Task ExecuteAsync(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
