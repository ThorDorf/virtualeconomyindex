using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.ExchangeRates;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;

/// <summary>
/// Fills <c>exchange_rates</c> from the European Central Bank file (architecture section 4.2, data sources section 2.11,
/// decision DATA-7). The same class runs a second time under <see cref="ExchangeRateSecondImportJob"/>; when the first
/// fetch already stored the day's rates, the second changes nothing.
/// </summary>
public partial class ExchangeRateImportJob(
    VirtualEconomyIndexDbContext database,
    IExchangeRateSource exchangeRateSource,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<ExchangeRateImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<ExchangeRateImportJob> logger) : IBackgroundJob
{
    public const string SourceName = "EuropeanCentralBank";

    public virtual string Name => nameof(ExchangeRateImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!connectorOptions.Get(SourceName).Enabled)
        {
            LogDisabled(Name);
            return JobStepResult.Completed(0, 0, "disabled");
        }

        var tableIsEmpty = !await database.Set<ExchangeRate>().AnyAsync(cancellationToken);
        var euroRates = tableIsEmpty
            ? await exchangeRateSource.GetLast90DaysAsync(cancellationToken)
            : await exchangeRateSource.GetLatestAsync(cancellationToken);

        var dollarRates = ExchangeRateConversion.ToDollarBased(euroRates);
        var currencyIdentifiers = await database.Set<Currency>().AsNoTracking()
            .ToDictionaryAsync(currency => currency.Code, currency => currency.Identifier, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var changedCount = 0;
        var unknownCurrencyCount = 0;
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var dateGroup in dollarRates.GroupBy(rate => rate.RateDate).OrderBy(group => group.Key))
        {
            var rateDate = dateGroup.Key;
            // The MySQL provider cannot read a DATE column into DateOnly, so existing rows are read without their date.
            var existing = await database.Set<ExchangeRate>().AsNoTracking()
                .Where(rate => rate.RateDate == rateDate)
                .Select(rate => new { rate.CurrencyIdentifier, rate.UnitsPerUnitedStatesDollar, rate.SourceName })
                .ToDictionaryAsync(rate => rate.CurrencyIdentifier, cancellationToken);

            foreach (var rate in dateGroup)
            {
                if (!currencyIdentifiers.TryGetValue(rate.CurrencyCode, out var currencyIdentifier))
                {
                    unknownCurrencyCount++;
                    continue;
                }

                if (!existing.TryGetValue(currencyIdentifier, out var stored))
                {
                    database.Set<ExchangeRate>().Add(new ExchangeRate
                    {
                        CurrencyIdentifier = currencyIdentifier,
                        RateDate = rateDate,
                        UnitsPerUnitedStatesDollar = rate.UnitsPerUnitedStatesDollar,
                        SourceName = SourceName,
                        ImportedAtUtc = nowUtc,
                    });
                    changedCount++;
                }
                else if (stored.UnitsPerUnitedStatesDollar != rate.UnitsPerUnitedStatesDollar || stored.SourceName != SourceName)
                {
                    var newValue = rate.UnitsPerUnitedStatesDollar;
                    await database.Set<ExchangeRate>()
                        .Where(row => row.CurrencyIdentifier == currencyIdentifier && row.RateDate == rateDate)
                        .ExecuteUpdateAsync(
                            setters => setters
                                .SetProperty(row => row.UnitsPerUnitedStatesDollar, newValue)
                                .SetProperty(row => row.SourceName, SourceName)
                                .SetProperty(row => row.ImportedAtUtc, nowUtc),
                            cancellationToken);
                    changedCount++;
                }
            }

            await database.SaveChangesAsync(cancellationToken);
            database.ChangeTracker.Clear();
        }

        // Year, month and day as numbers: the MySQL provider cannot read a DATE column into DateOnly in a projection.
        var newest = await database.Set<ExchangeRate>().AsNoTracking()
            .OrderByDescending(rate => rate.RateDate)
            .Select(rate => new { rate.RateDate.Year, rate.RateDate.Month, rate.RateDate.Day })
            .FirstOrDefaultAsync(cancellationToken);
        DateOnly? newestRateDate = newest is null ? null : new DateOnly(newest.Year, newest.Month, newest.Day);
        LogImported(Name, newestRateDate, changedCount > 0, changedCount, unknownCurrencyCount);

        var oldestAllowedDate = DateOnly.FromDateTime(nowUtc).AddDays(-options.Value.MaximumAgeDays);
        if (newestRateDate is null || newestRateDate < oldestAllowedDate)
        {
            throw new InvalidOperationException(
                $"The newest stored exchange rate is from {newestRateDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "no date"}, older than {options.Value.MaximumAgeDays} days; the stored rates stay in use.");
        }

        return JobStepResult.Completed(
            changedCount,
            0,
            string.Create(CultureInfo.InvariantCulture, $"Newest rate date {newestRateDate:yyyy-MM-dd}; {(changedCount > 0 ? "changed" : "unchanged")}: {changedCount} rows."));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: the European Central Bank source is disabled; nothing was imported.")]
    private partial void LogDisabled(string jobName);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: newest rate date {RateDate}, anything changed {AnythingChanged}, {ChangedCount} rows written, {UnknownCurrencyCount} rates skipped for unknown currencies.")]
    private partial void LogImported(string jobName, DateOnly? rateDate, bool anythingChanged, int changedCount, int unknownCurrencyCount);
}
