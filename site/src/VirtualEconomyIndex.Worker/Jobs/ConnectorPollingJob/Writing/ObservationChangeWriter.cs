using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>
/// Implementation of <see cref="IObservationChangeWriter"/>. It reads the summaries through
/// <see cref="IMarketplaceListingSummaryWriter"/>, the newest exchange rates through the context and the reference prices
/// of the batch in one set-based statement, lets <see cref="ObservationChangeDetector"/> decide, then writes observations
/// before summaries: a step lost after the observations were written is repeated with the same keys, which the writer
/// ignores (data model section 3, "Write rule").
/// </summary>
internal sealed partial class ObservationChangeWriter(
    IMarketplaceListingSummaryWriter summaryWriter,
    IPriceObservationWriter observationWriter,
    VirtualEconomyIndexDbContext context,
    MySqlDataSource dataSource,
    IOptions<ObservationChangeWriterOptions> options,
    ILogger<ObservationChangeWriter> logger) : IObservationChangeWriter
{
    // One statement for any number of variants: the identifiers arrive as one JSON array parameter.
    /// <summary>
    /// Only a price that at least 2 marketplaces agree on may reject an observation: otherwise the one wrong price behind it
    /// would keep every correct price out.
    /// </summary>
    private const string ReferencePriceStatement =
        "SELECT reference_prices.variant_identifier, reference_prices.price "
        + "FROM JSON_TABLE(@variantIdentifiers, '$[*]' COLUMNS (variant_identifier INT PATH '$')) AS requested "
        + "JOIN reference_prices ON reference_prices.variant_identifier = requested.variant_identifier "
        + "WHERE reference_prices.price IS NOT NULL AND reference_prices.marketplace_count >= 2";

    public async Task<PollWriteResult> WriteAsync(PollBatch batch, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);
        var settings = options.Value;

        // Rule a, then rule b.
        var summaries = await summaryWriter.GetCurrentStatesAsync(batch.MarketplaceIdentifier, cancellationToken).ConfigureAwait(false);
        var exchangeRates = NeedsConversion(batch)
            ? await LoadNewestExchangeRatesAsync(cancellationToken).ConfigureAwait(false)
            : new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var referencePrices = await LoadReferencePricesAsync(batch, cancellationToken).ConfigureAwait(false);

        // Rules c to g.
        var detection = ObservationChangeDetector.Detect(batch, summaries, exchangeRates, referencePrices, settings.OutlierRejectionFactor);

        if (detection.ObservationRows.Count > 0)
        {
            await observationWriter.WriteAsync(detection.ObservationRows, cancellationToken).ConfigureAwait(false);
        }

        foreach (var group in detection.SummaryGroups)
        {
            await summaryWriter.UpsertAsync(batch.MarketplaceIdentifier, group.Rows, group.SeenAtUtc, cancellationToken).ConfigureAwait(false);
        }

        foreach (var rejected in detection.RejectedObservations.Take(settings.RejectedObservationsLogged))
        {
            LogRejected(batch.ConnectorName, rejected.MarketHashName, rejected.Price, rejected.ReferencePrice);
        }

        var result = detection.Result;
        LogWritten(batch.ConnectorName, result.Seen, result.Changed, result.Rejected, result.Unconvertible, result.Delisted);
        return result;
    }

    private static bool NeedsConversion(PollBatch batch) =>
        batch.Observations.Any(matched =>
            !string.Equals(matched.Observation.CurrencyCode, ObservationChangeDetector.UnitedStatesDollarCode, StringComparison.OrdinalIgnoreCase));

    private async Task<Dictionary<string, decimal>> LoadNewestExchangeRatesAsync(CancellationToken cancellationToken)
    {
        var rates = context.Set<ExchangeRate>().AsNoTracking();

        // The newest day of each currency is found once per currency. Asked for every row, the 26 years of the central bank history take minutes.
        var newestDays = rates
            .GroupBy(rate => rate.CurrencyIdentifier)
            .Select(group => new { CurrencyIdentifier = group.Key, RateDate = group.Max(rate => rate.RateDate) });
        var newest = await rates
            .Join(
                newestDays,
                rate => new { rate.CurrencyIdentifier, rate.RateDate },
                day => new { day.CurrencyIdentifier, day.RateDate },
                (rate, day) => rate)
            .Join(
                context.Set<Currency>().AsNoTracking(),
                rate => rate.CurrencyIdentifier,
                currency => currency.Identifier,
                (rate, currency) => new { currency.Code, rate.UnitsPerUnitedStatesDollar })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var byCode = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var rate in newest)
        {
            byCode[rate.Code] = rate.UnitsPerUnitedStatesDollar;
        }

        // Prices in a game's own currency are stored as they are, never as dollars (decision URL-3): the rate 1 keeps them.
        var gameCurrencyCodes = await context.Set<Currency>()
            .AsNoTracking()
            .Where(currency => currency.CurrencyType == CurrencyType.GameCurrency)
            .Select(currency => currency.Code)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var code in gameCurrencyCodes)
        {
            byCode[code] = 1m;
        }

        return byCode;
    }

    private async Task<Dictionary<int, decimal>> LoadReferencePricesAsync(PollBatch batch, CancellationToken cancellationToken)
    {
        var prices = new Dictionary<int, decimal>();
        var variantIdentifiers = batch.Observations.Select(matched => matched.VariantIdentifier).Distinct().ToArray();
        if (variantIdentifiers.Length == 0)
        {
            return prices;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = ReferencePriceStatement;
        command.Parameters.AddWithValue("@variantIdentifiers", JsonSerializer.Serialize(variantIdentifiers));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            prices[reader.GetInt32(0)] = reader.GetDecimal(1);
        }

        return prices;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning,
        Message = "Rejected observation of connector {ConnectorName}: {MarketHashName} at {Price} United States dollars is more than the outlier factor away from the reference price {ReferencePrice}")]
    private partial void LogRejected(string connectorName, string marketHashName, decimal price, decimal referencePrice);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information,
        Message = "Wrote poll of connector {ConnectorName}: {SeenCount} seen, {ChangedCount} changed, {RejectedCount} rejected, {UnconvertibleCount} unconvertible, {DelistedCount} delisted")]
    private partial void LogWritten(string connectorName, int seenCount, int changedCount, int rejectedCount, int unconvertibleCount, int delistedCount);
}
