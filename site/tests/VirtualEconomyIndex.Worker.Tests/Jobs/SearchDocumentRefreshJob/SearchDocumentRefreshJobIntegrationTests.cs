using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.SearchDocumentRefreshJob;
using RefreshJob = VirtualEconomyIndex.Worker.Jobs.SearchDocumentRefreshJob.SearchDocumentRefreshJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SearchDocumentRefreshJob;

/// <summary>ING-045 rule 13 integration tests on <see cref="DatabaseFixture"/> with the real search document builder.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class SearchDocumentRefreshJobIntegrationTests : IClassFixture<SearchDocumentRefreshJobDatabaseReset>
{
    private const string SampleItemSlug = "ak-47-redline";

    private readonly DatabaseFixture fixture;

    public SearchDocumentRefreshJobIntegrationTests(DatabaseFixture fixture, SearchDocumentRefreshJobDatabaseReset reset)
    {
        this.fixture = fixture;
        reset.Fixture = fixture;
    }

    [Fact]
    public async Task TheSampleItemGetsItsSearchDocument()
    {
        await RunJobAsync();

        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var item = await database.Set<Item>().AsNoTracking().Where(candidate => candidate.Slug == SampleItemSlug).Select(candidate => new { candidate.Identifier, candidate.Name }).SingleAsync();
        var document = await database.Set<SearchDocument>().AsNoTracking()
            .SingleAsync(candidate => candidate.DocumentType == SearchDocumentType.Item && candidate.EntityIdentifier == item.Identifier);

        Assert.Equal("/cs2/items/ak-47-redline/", document.UrlPath);
        Assert.Equal(item.Name, document.Title);
    }

    [Fact]
    public async Task ARenamedItemsTitleIsUpdatedByTheNextRun()
    {
        await RunJobAsync();

        await using (var provider = fixture.CreateServiceProvider(_ => { }))
        {
            var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await database.Set<Item>()
                .Where(candidate => candidate.Slug == SampleItemSlug)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.Name, "AK-47 | Renamed For Test"));
        }

        await RunJobAsync();

        await using var verification = fixture.CreateServiceProvider(_ => { });
        var verificationDatabase = verification.GetRequiredService<VirtualEconomyIndexDbContext>();
        var item = await verificationDatabase.Set<Item>().AsNoTracking().Where(candidate => candidate.Slug == SampleItemSlug).Select(candidate => new { candidate.Identifier, candidate.Name }).SingleAsync();
        var document = await verificationDatabase.Set<SearchDocument>().AsNoTracking()
            .SingleAsync(candidate => candidate.DocumentType == SearchDocumentType.Item && candidate.EntityIdentifier == item.Identifier);
        Assert.Equal("AK-47 | Renamed For Test", document.Title);
    }

    [Fact]
    public async Task ASecondRunOverUnchangedSourcesUpdatesZeroRows()
    {
        var firstResult = await RunJobAsync();
        var before = await SnapshotAsync();

        var secondResult = await RunJobAsync();

        Assert.True(firstResult.IsComplete);
        Assert.Equal(0, secondResult.ProcessedCount);
        Assert.Equal(before, await SnapshotAsync());
    }

    private async Task<JobStepResult> RunJobAsync()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddSearchDocumentRefreshJob(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var job = scope.ServiceProvider.GetRequiredService<RefreshJob>();
        var now = fixture.TimeProvider.GetUtcNow().UtcDateTime;
        var context = new JobStepContext(1, now, now.AddMinutes(10), now, null, null);
        return await job.RunStepAsync(context, CancellationToken.None);
    }

    private async Task<List<string>> SnapshotAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var documents = await database.Set<SearchDocument>().AsNoTracking()
            .OrderBy(document => document.Identifier)
            .ToListAsync();
        return documents
            .Select(document => string.Join('|', document.Identifier, document.DocumentType, document.EntityIdentifier, document.Title, document.SearchText, document.UrlPath, document.ImageFileName, document.PopularityScore))
            .ToList();
    }
}
