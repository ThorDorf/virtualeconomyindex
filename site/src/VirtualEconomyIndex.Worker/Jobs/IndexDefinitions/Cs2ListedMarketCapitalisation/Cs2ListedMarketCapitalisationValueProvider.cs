using System.Globalization;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.Cs2ListedMarketCapitalisation;

/// <summary>
/// The value of the index "CS2 listed market capitalisation" (task ING-039): <c>listed_value</c> of the newest game snapshot of
/// <c>MarketCapitalisationJob</c> at most <c>MaximumAgeHours</c> old, and at 00:00 the daily close of that time. A snapshot without
/// a priced variant, such as the daily close of the first day, is no value: the index never says the market is worth nothing.
/// </summary>
public sealed class Cs2ListedMarketCapitalisationValueProvider(
    MySqlDataSource dataSource,
    IOptions<Cs2ListedMarketCapitalisationOptions> options) : IIndexDirectValueProvider
{
    /// <summary>The value of <c>SelectionRule</c> in the definition.</summary>
    public const string RuleName = "Cs2ListedMarketCapitalisation";

    private const string Statement = """
        SELECT snapshot.listed_value
        FROM market_capitalisation_snapshots AS snapshot
        INNER JOIN indexes AS market_index ON market_index.game_identifier = snapshot.scope_identifier
        WHERE market_index.identifier = @indexIdentifier AND snapshot.scope_type = @scopeType
            AND snapshot.snapshot_at_utc BETWEEN @oldestUtc AND @asOfUtc
            AND (snapshot.is_daily_close = 1 OR @isMidnight = 0)
            AND snapshot.priced_variant_count > 0
        ORDER BY snapshot.snapshot_at_utc DESC
        LIMIT 1
        """;

    public string SelectionRuleName => RuleName;

    public async Task<decimal?> GetValueAsync(short indexIdentifier, DateTime asOfUtc, CancellationToken cancellationToken)
    {
        var isMidnight = asOfUtc.TimeOfDay == TimeSpan.Zero;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@indexIdentifier", indexIdentifier);
        command.Parameters.AddWithValue("@scopeType", nameof(CapitalisationScopeType.Game));
        command.Parameters.AddWithValue("@asOfUtc", asOfUtc);
        command.Parameters.AddWithValue("@oldestUtc", isMidnight ? asOfUtc : asOfUtc.AddHours(-options.Value.MaximumAgeHours));
        command.Parameters.AddWithValue("@isMidnight", isMidnight);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is null or DBNull ? null : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    }
}
