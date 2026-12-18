using System.Net;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.ExchangeRates;

public sealed class EuropeanCentralBankClientTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task LatestReturnsTheRatesOfTheRecordedDailyFile()
    {
        using ExchangeRateTestContext context = new();

        var rates = await context.Source.GetLatestAsync(CancellationToken.None);

        Assert.Contains(rates, rate => rate.CurrencyCode == "USD" && rate.UnitsPerEuro == 1.0711m);
        Assert.Contains(rates, rate => rate.CurrencyCode == "EUR" && rate.UnitsPerEuro == 1m);
        Assert.Single(context.Handler.ReceivedRequests);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task NinetyDayCallReadsTheHistoricalFile()
    {
        using ExchangeRateTestContext context = new();

        var rates = await context.Source.GetLast90DaysAsync(CancellationToken.None);

        Assert.Equal(5, rates.Select(rate => rate.RateDate).Distinct().Count());
        Assert.EndsWith("/stats/eurofxref/eurofxref-hist-90d.xml", context.Handler.ReceivedRequests.Single().RequestUri!.AbsolutePath, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task HttpTooManyRequestsPausesTheConnectorAfterOneRequest()
    {
        using ExchangeRateTestContext context = new(latestStatus: HttpStatusCode.TooManyRequests);

        await Assert.ThrowsAsync<ConnectorPausedException>(() => context.Source.GetLatestAsync(CancellationToken.None));

        Assert.Single(context.Handler.ReceivedRequests);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task KillSwitchOffSendsNoRequestAndReturnsNoRates()
    {
        using ExchangeRateTestContext context = new(enabled: false);

        var rates = await context.Source.GetLatestAsync(CancellationToken.None);

        Assert.Empty(rates);
        Assert.Empty(context.Handler.ReceivedRequests);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void ConnectorFragmentIsDisabledAndCarriesEveryRequiredKey()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.EuropeanCentralBank.json");
        IConfiguration configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

        IConfigurationSection section = configuration.GetSection("Connectors:EuropeanCentralBank");
        Assert.False(section.GetValue<bool>("Enabled"));
        Assert.True(section.GetValue<bool>("DisplayEnabled"));
        Assert.Equal("https://www.ecb.europa.eu/stats/eurofxref/", section["BaseAddress"]);
        Assert.Equal(3600, section.GetValue<int>("PollingIntervalSeconds"));
        Assert.Equal(1, section.GetValue<int>("RateLimit:TokenLimit"));
        Assert.Equal(1, section.GetValue<int>("RateLimit:TokensPerPeriod"));
        Assert.Equal(60, section.GetValue<int>("RateLimit:PeriodSeconds"));
        Assert.Equal("Exchange rates: European Central Bank euro foreign exchange reference rates.", section["AttributionText"]);
        Assert.False(string.IsNullOrWhiteSpace(section["TermsUrl"]));
        Assert.False(string.IsNullOrWhiteSpace(section["TermsReviewedOnDate"]));
    }
}
