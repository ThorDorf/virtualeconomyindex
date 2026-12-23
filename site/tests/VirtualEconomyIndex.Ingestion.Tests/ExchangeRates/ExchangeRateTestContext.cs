using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.ExchangeRates;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.ExchangeRates;

/// <summary>The European Central Bank client wired to recorded files, a fake clock and generous rate limits.</summary>
internal sealed class ExchangeRateTestContext : IDisposable
{
    private const string RequestPathPrefix = "/stats/eurofxref/";

    private readonly ServiceProvider provider;

    public ExchangeRateTestContext(bool enabled = true, HttpStatusCode? latestStatus = null)
    {
        string configurationFolder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(configurationFolder, "Ingestion.EuropeanCentralBank.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Connectors:EuropeanCentralBank:Enabled"] = enabled ? "true" : "false",
                ["Connectors:EuropeanCentralBank:RateLimit:TokenLimit"] = "1000",
                ["Connectors:EuropeanCentralBank:RateLimit:TokensPerPeriod"] = "1000",
                ["Connectors:EuropeanCentralBank:RateLimit:PeriodSeconds"] = "1",
            })
            .Build();

        TimeProvider = new FakeTimeProvider(ConnectorTestHarness.StartTime);
        Handler = new RecordedResponseHandler();
        if (latestStatus is { } status)
        {
            Handler.MapStatus(HttpMethod.Get, RequestPathPrefix + "eurofxref-daily.xml", status);
        }
        else
        {
            Handler.Map(HttpMethod.Get, RequestPathPrefix + "eurofxref-daily.xml", DailyFixturePath);
        }

        Handler.Map(HttpMethod.Get, RequestPathPrefix + "eurofxref-hist-90d.xml", NinetyDaysFixturePath);
        Handler.Map(HttpMethod.Get, RequestPathPrefix + "eurofxref-hist.xml", FullHistoryFixturePath);

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(TimeProvider);
        services.AddEuropeanCentralBank(configuration);
        RecordedResponseHandler handler = Handler;
        services.AddHttpClient(EuropeanCentralBankClient.ConnectorName).ConfigurePrimaryHttpMessageHandler(() => handler);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        Source = provider.GetRequiredService<IExchangeRateSource>();
    }

    public static string DailyFixturePath => Path.Combine(AppContext.BaseDirectory, "ExchangeRates", "Fixtures", "eurofxref-daily-documentation-example.xml");

    public static string NinetyDaysFixturePath => Path.Combine(AppContext.BaseDirectory, "ExchangeRates", "Fixtures", "eurofxref-hist-90d-documentation-example.xml");

    public static string FullHistoryFixturePath => Path.Combine(AppContext.BaseDirectory, "ExchangeRates", "Fixtures", "eurofxref-hist-documentation-example.xml");

    public FakeTimeProvider TimeProvider { get; }

    public RecordedResponseHandler Handler { get; }

    public IExchangeRateSource Source { get; }

    public void Dispose() => provider.Dispose();
}
