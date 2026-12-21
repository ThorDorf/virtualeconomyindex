using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.History.Contract;

public sealed class SourceHistoryClientRegistrationTests
{
    [Fact]
    public void RegistersTheClientAsItselfAndAsTheContractAndBuildsItsNamedHttpClient()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ingestion:UserAgent"] = "test-agent",
                ["Connectors:FakeHistory:BaseAddress"] = "https://history.invalid/",
                ["Connectors:FakeHistory:PollingIntervalSeconds"] = "60",
                ["Connectors:FakeHistory:RateLimit:TokenLimit"] = "1",
                ["Connectors:FakeHistory:RateLimit:TokensPerPeriod"] = "1",
                ["Connectors:FakeHistory:RateLimit:PeriodSeconds"] = "1",
            })
            .Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSourceHistoryClient<FakeHistoryClient>(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();

        ISourceHistoryClient contract = provider.GetRequiredService<ISourceHistoryClient>();

        Assert.Same(provider.GetRequiredService<FakeHistoryClient>(), contract);
        Assert.Equal("https://history.invalid/", provider.GetRequiredService<IHttpClientFactory>().CreateClient("FakeHistory").BaseAddress!.ToString());
    }

    [Fact]
    public async Task ClientWithoutPerItemSeriesThrowsNotSupported()
    {
        FakeHistoryClient client = new();

        await Assert.ThrowsAsync<NotSupportedException>(() => client.GetDailySeriesAsync("cs2", "x", CancellationToken.None));
    }

    private sealed class FakeHistoryClient : ISourceHistoryClient, INamedConnector
    {
        public static string StaticConnectorName => "FakeHistory";

        public string SourceName => StaticConnectorName;

        public bool SupportsPerItemSeries => false;

        public Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SourceWindowStatistic>>([]);
    }
}
