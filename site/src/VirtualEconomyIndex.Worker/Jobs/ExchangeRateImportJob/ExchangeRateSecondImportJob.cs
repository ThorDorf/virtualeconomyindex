using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Ingestion.ExchangeRates;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;

/// <summary>The second fetch of the day (17:30 Coordinated Universal Time): the same work under its own schedule name.</summary>
public sealed class ExchangeRateSecondImportJob(
    VirtualEconomyIndexDbContext database,
    IExchangeRateSource exchangeRateSource,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<ExchangeRateImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<ExchangeRateImportJob> logger)
    : ExchangeRateImportJob(database, exchangeRateSource, connectorOptions, options, timeProvider, logger)
{
    public override string Name => nameof(ExchangeRateSecondImportJob);
}
