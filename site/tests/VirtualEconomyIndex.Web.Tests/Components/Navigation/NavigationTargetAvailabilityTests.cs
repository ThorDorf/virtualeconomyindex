using System.Data.Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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
    public async Task A_failed_lookup_hides_the_link_and_is_not_remembered()
    {
        var documents = new CountingDocumentService { Failure = new FakeDatabaseException() };
        var availability = Create(documents);

        Assert.False(await availability.IsContentAvailableAsync("/about/", CancellationToken.None));
        Assert.False(await availability.IsContentAvailableAsync("/about/", CancellationToken.None));

        Assert.Equal(2, documents.Calls);
    }

    private static NavigationTargetAvailability Create(IContentDocumentService documents)
    {
        var services = new ServiceCollection().AddSingleton(documents).BuildServiceProvider();
        return new NavigationTargetAvailability(
            services.GetRequiredService<IServiceScopeFactory>(),
            new MemoryCache(new MemoryCacheOptions()),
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

        public Exception? Failure { get; init; }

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
