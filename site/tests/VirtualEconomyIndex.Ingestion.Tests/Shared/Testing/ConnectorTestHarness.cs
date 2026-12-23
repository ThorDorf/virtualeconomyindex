using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

/// <summary>Creates <see cref="ConnectorTestHarness{TConnector}"/> instances.</summary>
internal static class ConnectorTestHarness
{
    public static readonly DateTimeOffset StartTime = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private const int TestTokensPerSecond = 1000;

    /// <summary>
    /// Builds the connector from <c>Configuration/Ingestion.Shared.json</c>, the connector's own fragment
    /// <c>Configuration/Ingestion.&lt;ConnectorName&gt;.json</c> (read when the file exists; the connector tests assert that
    /// it does) and <paramref name="configurationOverrides"/>, which win over both. Every rate limit is 1,000 tokens per
    /// second, the clock is a <see cref="FakeTimeProvider"/> at 2027-01-01 12:00:00 and the primary handler of the
    /// connector's named client is a <see cref="RecordedResponseHandler"/>.
    /// </summary>
    public static ConnectorTestHarness<TConnector> Create<TConnector>(
        Action<IServiceCollection, IConfiguration> register,
        IDictionary<string, string?> configurationOverrides)
        where TConnector : class, IMarketplaceConnector, INamedConnector
    {
        ArgumentNullException.ThrowIfNull(register);
        ArgumentNullException.ThrowIfNull(configurationOverrides);

        string connectorName = TConnector.StaticConnectorName;
        string configurationFolder = Path.Combine(AppContext.BaseDirectory, "Configuration");

        ConfigurationBuilder builder = new();
        builder.AddJsonFile(Path.Combine(configurationFolder, "Ingestion.Shared.json"), optional: false);
        builder.AddJsonFile(Path.Combine(configurationFolder, $"Ingestion.{connectorName}.json"), optional: true);
        builder.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"Connectors:{connectorName}:RateLimit:TokenLimit"] = TestTokensPerSecond.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [$"Connectors:{connectorName}:RateLimit:TokensPerPeriod"] = TestTokensPerSecond.ToString(System.Globalization.CultureInfo.InvariantCulture),
            [$"Connectors:{connectorName}:RateLimit:PeriodSeconds"] = "1",
        });
        builder.AddInMemoryCollection(configurationOverrides);
        IConfiguration configuration = builder.Build();

        FakeTimeProvider timeProvider = new(StartTime);
        RecordedResponseHandler handler = new();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(timeProvider);
        register(services, configuration);
        // Every client, not only the connector's own: no test reaches a real marketplace.
        services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(client => client.PrimaryHandler = handler));

        ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        return new ConnectorTestHarness<TConnector>(provider, provider.GetRequiredService<TConnector>(), handler, timeProvider);
    }
}

/// <summary>A connector wired to recorded responses, a fake clock and generous rate limits.</summary>
internal sealed class ConnectorTestHarness<TConnector> : IDisposable
    where TConnector : class, IMarketplaceConnector
{
    private readonly ServiceProvider provider;

    internal ConnectorTestHarness(ServiceProvider provider, TConnector connector, RecordedResponseHandler handler, FakeTimeProvider timeProvider)
    {
        this.provider = provider;
        Connector = connector;
        Handler = handler;
        TimeProvider = timeProvider;
    }

    public TConnector Connector { get; }

    public RecordedResponseHandler Handler { get; }

    public FakeTimeProvider TimeProvider { get; }

    /// <summary>Enumerates <see cref="IMarketplaceConnector.FetchAsync"/> to the end; the default context is game <c>cs2</c>, source game key <c>730</c>.</summary>
    public async Task<List<MarketplaceObservation>> FetchAllAsync(ConnectorFetchContext? context = null)
    {
        ConnectorFetchContext fetchContext = context ?? new ConnectorFetchContext(
            GameSlug: "cs2",
            SourceGameKey: "730",
            PollStartedAtUtc: TimeProvider.GetUtcNow().UtcDateTime,
            RequestedMarketHashNames: [],
            ResumeCursor: null);

        List<MarketplaceObservation> observations = [];
        await foreach (MarketplaceObservation observation in Connector.FetchAsync(fetchContext, CancellationToken.None))
        {
            observations.Add(observation);
        }

        return observations;
    }

    public void Dispose() => provider.Dispose();
}
