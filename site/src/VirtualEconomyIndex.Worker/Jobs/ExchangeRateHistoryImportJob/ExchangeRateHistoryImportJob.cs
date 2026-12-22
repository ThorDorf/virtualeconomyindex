using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Ingestion.ExchangeRates;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.ExchangeRateImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ExchangeRateHistoryImportJob;

/// <summary>
/// Puts every euro reference rate since 1999 into <c>exchange_rates</c> (decisions DATA-7 and DATA-10, data sources section
/// 2.11), so that euro-priced history converts at the rate of its own day. The first run downloads <c>eurofxref-hist.xml</c>
/// and writes it in steps, oldest date first; every later run reads only <c>eurofxref-hist-90d.xml</c> and repairs the last
/// 90 days. Rates are converted exactly as <see cref="ExchangeRateImportJob.ExchangeRateImportJob"/> converts them, and a
/// row whose value is unchanged is left alone, including its <c>imported_at_utc</c>.
/// </summary>
public sealed partial class ExchangeRateHistoryImportJob(
    VirtualEconomyIndexDbContext database,
    MySqlDataSource dataSource,
    IExchangeRateSource exchangeRateSource,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<ExchangeRateHistoryImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<ExchangeRateHistoryImportJob> logger) : IBackgroundJob
{
    // Written like this so a value that did not change leaves imported_at_utc alone: MySQL evaluates the assignments in order.
    private const string UpsertSuffix = """
         AS incoming
        ON DUPLICATE KEY UPDATE
            exchange_rates.imported_at_utc = IF(exchange_rates.units_per_united_states_dollar = incoming.units_per_united_states_dollar AND exchange_rates.source_name = incoming.source_name, exchange_rates.imported_at_utc, incoming.imported_at_utc),
            exchange_rates.units_per_united_states_dollar = incoming.units_per_united_states_dollar,
            exchange_rates.source_name = incoming.source_name
        """;

    public string Name => nameof(ExchangeRateHistoryImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!connectorOptions.Get(ExchangeRateImportJob.ExchangeRateImportJob.SourceName).Enabled)
        {
            LogDisabled(Name);
            return JobStepResult.Completed(0, 0, "disabled");
        }

        var state = ExchangeRateHistoryImportJobState.Parse(context.SavedState);
        var isFullHistoryRun = state is not null || context.PreviousSuccessStartedAtUtc is null;
        var euroRates = isFullHistoryRun
            ? await exchangeRateSource.GetFullHistoryAsync(cancellationToken)
            : await exchangeRateSource.GetLast90DaysAsync(cancellationToken);

        var currencyIdentifiers = await database.Set<Currency>().AsNoTracking()
            .ToDictionaryAsync(currency => currency.Code, currency => currency.Identifier, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var dateGroups = ExchangeRateConversion.ToDollarBased(euroRates)
            .Where(rate => state is null || rate.RateDate > state.LastWrittenDate)
            .GroupBy(rate => rate.RateDate)
            .OrderBy(group => group.Key)
            .ToList();

        var unknownCurrencyCount = 0;
        var knownRatesByDate = new List<(DateOnly RateDate, List<StoredRate> Rates)>(dateGroups.Count);
        foreach (var dateGroup in dateGroups)
        {
            var known = new List<StoredRate>();
            foreach (var rate in dateGroup)
            {
                if (currencyIdentifiers.TryGetValue(rate.CurrencyCode, out var currencyIdentifier))
                {
                    known.Add(new StoredRate(rate.RateDate, currencyIdentifier, rate.UnitsPerUnitedStatesDollar));
                }
                else
                {
                    unknownCurrencyCount++;
                }
            }

            knownRatesByDate.Add((dateGroup.Key, known));
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var rowsWritten = 0;
        var dateIndex = 0;
        DateOnly? lastWrittenDate = state?.LastWrittenDate;
        while (dateIndex < knownRatesByDate.Count)
        {
            // Whole dates go into one statement, at least one date, at most BatchRowCount rows when a date allows it.
            var batch = new List<StoredRate>();
            while (dateIndex < knownRatesByDate.Count
                && (batch.Count == 0 || batch.Count + knownRatesByDate[dateIndex].Rates.Count <= options.Value.BatchRowCount))
            {
                batch.AddRange(knownRatesByDate[dateIndex].Rates);
                lastWrittenDate = knownRatesByDate[dateIndex].RateDate;
                dateIndex++;
            }

            await WriteBatchAsync(batch, nowUtc, cancellationToken);
            rowsWritten += batch.Count;

            if (dateIndex < knownRatesByDate.Count && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                var remainingDates = knownRatesByDate.Count - dateIndex;
                LogStep(Name, isFullHistoryRun, rowsWritten, remainingDates, unknownCurrencyCount);
                return JobStepResult.Continue(
                    new ExchangeRateHistoryImportJobState(lastWrittenDate!.Value).Serialise(),
                    rowsWritten,
                    0,
                    remainingDates,
                    string.Create(CultureInfo.InvariantCulture, $"Wrote {rowsWritten} rows up to {lastWrittenDate:yyyy-MM-dd}; {remainingDates} dates remain."));
            }
        }

        LogStep(Name, isFullHistoryRun, rowsWritten, 0, unknownCurrencyCount);
        return JobStepResult.Completed(
            rowsWritten,
            0,
            string.Create(CultureInfo.InvariantCulture, $"{(isFullHistoryRun ? "Full history" : "Last 90 days")}: {rowsWritten} rows, {unknownCurrencyCount} rates skipped for unknown currencies."));
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Security",
        "CA2100:Review SQL queries for security vulnerabilities",
        Justification = "The statement text is built only from constants and parameter placeholders numbered by a loop counter; every value is a parameter.")]
    private async Task WriteBatchAsync(
        List<StoredRate> batch,
        DateTime importedAtUtc,
        CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
        {
            return;
        }

        StringBuilder statement = new("INSERT INTO exchange_rates (currency_identifier, rate_date, units_per_united_states_dollar, source_name, imported_at_utc) VALUES ");
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.Parameters.AddWithValue("@sourceName", ExchangeRateImportJob.ExchangeRateImportJob.SourceName);
        command.Parameters.AddWithValue("@importedAtUtc", importedAtUtc);
        for (var index = 0; index < batch.Count; index++)
        {
            statement.Append(index == 0 ? "" : ", ")
                .Append(CultureInfo.InvariantCulture, $"(@c{index}, @d{index}, @u{index}, @sourceName, @importedAtUtc)");
            command.Parameters.AddWithValue($"@c{index}", batch[index].CurrencyIdentifier);
            command.Parameters.AddWithValue($"@d{index}", batch[index].RateDate.ToDateTime(TimeOnly.MinValue));
            command.Parameters.AddWithValue($"@u{index}", batch[index].UnitsPerUnitedStatesDollar);
        }

        command.CommandText = statement.Append(UpsertSuffix).ToString();
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private readonly record struct StoredRate(DateOnly RateDate, short CurrencyIdentifier, decimal UnitsPerUnitedStatesDollar);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: the European Central Bank source is disabled; nothing was imported.")]
    private partial void LogDisabled(string jobName);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: full history run {IsFullHistoryRun}, {RowsWritten} rows written, {RemainingDates} dates remain, {UnknownCurrencyCount} rates skipped for unknown currencies.")]
    private partial void LogStep(string jobName, bool isFullHistoryRun, int rowsWritten, int remainingDates, int unknownCurrencyCount);
}
