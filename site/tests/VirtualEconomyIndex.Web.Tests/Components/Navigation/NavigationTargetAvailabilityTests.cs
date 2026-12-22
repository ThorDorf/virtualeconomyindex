using System.Data.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using static VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages.MethodologyTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

public sealed class NavigationTargetAvailabilityTests
{
    [Fact]
    public async Task A_path_is_available_only_when_the_document_service_serves_a_document_there()
    {
        var documents = new CountingDocumentService(Document("/about/", "About"));
        var availability = Create(documents);

        Assert.True(await availability.IsContentAvailableAsync("/about/", CancellationToken.None));
        Assert.False(await availability.IsContentAvailableAsync("/contact/", CancellationToken.None));
    }

    [Fact]
    public async Task The_answer_is_remembered()
    {
        var documents = new CountingDocumentService(Document("/about/", "About"));
        var availability = Create(documents);

        await availability.IsContentAvailableAsync("/about/", CancellationToken.None);
        await availability.IsContentAvailableAsync("/about/", CancellationToken.None);
        await availability.IsContentAvailableAsync("/contact/", CancellationToken.None);
        await availability.IsContentAvailableAsync("/contact/", CancellationToken.None);

        Assert.Equal(2, documents.Calls);
    }

    [Fact]
    public async Task A_failed_lookup_pauses_every_lookup_for_a_short_time_and_then_asks_again()
    {
        var clock = new FakeTimeProvider();
        var documents = new CountingDocumentService(Document("/about/", "About")) { Failure = new FakeDatabaseException() };
        var availability = Create(documents, clock);

        Assert.False(await availability.IsContentAvailableAsync("/about/", CancellationToken.None));
        Assert.False(await availability.IsContentAvailableAsync("/contact/", CancellationToken.None));
        Assert.True(availability.IsPausedAfterFailure);
        Assert.Equal(1, documents.Calls);

        documents.Failure = null;
        clock.Advance(TimeSpan.FromSeconds(new NavigationOptions().FailurePauseSeconds + 1));

        Assert.False(availability.IsPausedAfterFailure);
        Assert.True(await availability.IsContentAvailableAsync("/about/", CancellationToken.None));
    }

    [Fact]
    public async Task A_remembered_answer_is_still_used_while_lookups_are_paused()
    {
        var documents = new CountingDocumentService(Document("/about/", "About"));
        var availability = Create(documents);
        await availability.IsContentAvailableAsync("/about/", CancellationToken.None);
        documents.Failure = new FakeDatabaseException();

        Assert.False(await availability.IsContentAvailableAsync("/contact/", CancellationToken.None));

        Assert.True(availability.IsPausedAfterFailure);
        Assert.True(await availability.IsContentAvailableAsync("/about/", CancellationToken.None));
    }

    private static NavigationTargetAvailability Create(IContentDocumentService documents, FakeTimeProvider? clock = null)
    {
        var services = new ServiceCollection().AddSingleton(documents).BuildServiceProvider();
        return new NavigationTargetAvailability(
            services.GetRequiredService<IServiceScopeFactory>(),
            new MemoryCache(new MemoryCacheOptions { Clock = new MemoryCacheClock(clock ?? new FakeTimeProvider()) }),
            Options.Create(new NavigationOptions()),
            NullLogger<NavigationTargetAvailability>.Instance);
    }

    private sealed class FakeDatabaseException : DbException
    {
        public FakeDatabaseException()
            : base("The database cannot be reached.")
        {
        }
    }

    private sealed class CountingDocumentService(params ContentDocument[] documents) : IContentDocumentService
    {
        public int Calls { get; private set; }

        public Exception? Failure { get; set; }

        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken)
        {
            Calls++;
            if (Failure is not null)
            {
                throw Failure;
            }

            return Task.FromResult(documents.FirstOrDefault(document => document.UrlPath == urlPath));
        }

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContentSummary>>([]);
    }
}
