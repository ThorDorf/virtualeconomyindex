using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;

/// <summary>
/// The selection rule of an index over the most traded items of a game (task EXP-010): the variants with the highest value traded
/// per day, on average over the window, in the currency the prices are stored in. A day without trades counts as nothing traded.
/// It is not tied to a game: the definition names the game and its <c>Rule</c> section the sources of the volumes.
/// </summary>
public sealed partial class TradedValueSelectionRule(
    MySqlDataSource dataSource,
    IConfiguration configuration,
    ILogger<TradedValueSelectionRule> logger) : IIndexSelectionRule
{
    /// <summary>The value of <c>SelectionRule</c> in a definition.</summary>
    public const string RuleName = "TradedValue";

    private const string StatementPrefix = """
        SELECT traded.variant_identifier, SUM(traded.traded_value) / @windowDays AS daily_value
        FROM (
            SELECT daily.variant_identifier, daily.price_date, MAX(daily.price_amount * daily.volume) AS traded_value
            FROM source_price_daily AS daily
            JOIN item_variants AS variant ON variant.identifier = daily.variant_identifier
            JOIN games AS game ON game.identifier = variant.game_identifier AND game.slug = @gameSlug
            WHERE daily.price_date BETWEEN @firstDate AND @lastDate AND daily.volume > 0 AND daily.price_amount > 0 AND daily.source_name IN (
        """;

    private const string StatementSuffix = """
        )
            GROUP BY daily.variant_identifier, daily.price_date
        ) AS traded
        WHERE (SELECT COUNT(*) FROM reference_price_daily AS history
            WHERE history.variant_identifier = traded.variant_identifier AND history.close_price IS NOT NULL
                AND history.price_date > DATE_SUB(@lastDate, INTERVAL 1 YEAR) AND history.price_date <= @lastDate) >= @minimumHistoryDays
        GROUP BY traded.variant_identifier
        HAVING COUNT(*) >= @minimumTradedDays
        ORDER BY daily_value DESC, traded.variant_identifier
        LIMIT @constituentCount
        """;

    public string SelectionRuleName => RuleName;

    public async Task<IReadOnlyList<IndexCandidate>> SelectAsync(
        IndexDefinitionOptions definition,
        short indexIdentifier,
        DateOnly asOfDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var rule = new TradedValueRuleOptions();
        configuration.GetSection($"{IndexDefinitionOptions.SectionPath(definition.Slug)}:Rule").Bind(rule);
        Validator.ValidateObject(rule, new ValidationContext(rule), validateAllProperties: true);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var sourceParameters = rule.SourceNames.Select((_, position) => "@source" + position.ToString(CultureInfo.InvariantCulture)).ToList();
#pragma warning disable CA2100 // The text holds only fixed SQL and generated parameter names.
        command.CommandText = StatementPrefix + string.Join(", ", sourceParameters) + StatementSuffix;
#pragma warning restore CA2100
        for (var position = 0; position < sourceParameters.Count; position++)
        {
            command.Parameters.AddWithValue(sourceParameters[position], rule.SourceNames[position]);
        }

        command.Parameters.AddWithValue("@gameSlug", definition.GameSlug);
        command.Parameters.AddWithValue("@windowDays", rule.WindowDays);
        command.Parameters.AddWithValue("@firstDate", asOfDate.AddDays(1 - rule.WindowDays).ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@lastDate", asOfDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@minimumHistoryDays", rule.MinimumHistoryDays);
        command.Parameters.AddWithValue("@minimumTradedDays", rule.MinimumTradedDays);
        command.Parameters.AddWithValue("@constituentCount", definition.ConstituentCount > 0 ? definition.ConstituentCount : int.MaxValue);

        var candidates = new List<IndexCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            candidates.Add(new IndexCandidate(reader.GetInt32(0), reader.GetDecimal(1)));
        }

        LogSelected(definition.Slug, asOfDate, candidates.Count);

        // While the history is still being imported there are too few items. A basket of those would stay, so there is none yet.
        return candidates.Count < definition.ConstituentCount ? [] : candidates;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Index {IndexSlug} selection as of {AsOfDate:yyyy-MM-dd} by traded value: {SelectedCount} selected.")]
    private partial void LogSelected(string indexSlug, DateOnly asOfDate, int selectedCount);
}
