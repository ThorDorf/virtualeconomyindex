using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Http;

/// <summary>
/// Builds a service provider from the shared fragment plus an <c>Example</c> connector section, with a
/// <see cref="FakeTimeProvider"/> and, unless told otherwise, a <see cref="StubHttpMessageHandler"/> as primary handler.
/// </summary>
internal sealed class PipelineTestContext : IDisposable
{
    public static readonly DateTimeOffset StartTime = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private PipelineTestContext(ServiceProvider provider, FakeTimeProvider timeProvider, StubHttpMessageHandler handler, IConfiguration configuration)
    {
        Provider = provider;
        TimeProvider = timeProvider;
        Handler = handler;
        Configuration = configuration;
    }

    public ServiceProvider Provider { get; }

    public FakeTimeProvider TimeProvider { get; }

    public StubHttpMessageHandler Handler { get; }

    public IConfiguration Configuration { get; }

    public ConnectorPauseRegistry PauseRegistry => Provider.GetRequiredService<ConnectorPauseRegistry>();

    public static string SharedFragmentPath => Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.Shared.json");

    public static PipelineTestContext Create(IDictionary<string, string?>? overrides = null, bool replacePrimaryHandler = true)
    {
        Dictionary<string, string?> values = new()
        {
            ["Connectors:Example:BaseAddress"] = "https://api.example.test/v1/",
            ["Connectors:Example:PollingIntervalSeconds"] = "300",
            ["Connectors:Example:RateLimit:TokenLimit"] = "1000",
            ["Connectors:Example:RateLimit:TokensPerPeriod"] = "1000",
            ["Connectors:Example:RateLimit:PeriodSeconds"] = "1",
        };
        foreach ((string key, string? value) in overrides ?? new Dictionary<string, string?>())
        {
            values[key] = value;
        }

        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(SharedFragmentPath, optional: false)
            .AddInMemoryCollection(values)
            .Build();

        FakeTimeProvider timeProvider = new(StartTime);
        StubHttpMessageHandler handler = new();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(timeProvider);
        services.AddMarketplaceConnector<ExampleConnector>(configuration);
        if (replacePrimaryHandler)
        {
            services.AddHttpClient(ExampleConnector.StaticConnectorName)
                .ConfigurePrimaryHttpMessageHandler(() => handler);
        }

        ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        return new PipelineTestContext(provider, timeProvider, handler, configuration);
    }

    public HttpClient CreateClient() =>
        Provider.GetRequiredService<IHttpClientFactory>().CreateClient(ExampleConnector.StaticConnectorName);

    /// <summary>Sends one GET and advances fake time while it is pending, so retry delays elapse.</summary>
    public async Task<HttpResponseMessage> SendAdvancingTimeAsync(HttpClient client)
    {
        Task<HttpResponseMessage> sending = client.GetAsync(new Uri("prices", UriKind.Relative));
        return await CompleteAdvancingTimeAsync(sending);
    }

    /// <summary>Advances fake time while <paramref name="sending"/> is pending, then returns its response.</summary>
    public async Task<HttpResponseMessage> CompleteAdvancingTimeAsync(Task<HttpResponseMessage> sending)
    {
        for (int step = 0; step < 10_000 && !sending.IsCompleted; step++)
        {
            TimeProvider.Advance(TimeSpan.FromMilliseconds(500));
            await Task.Delay(1);
        }

        return await sending;
    }

    public void Dispose() => Provider.Dispose();
}
