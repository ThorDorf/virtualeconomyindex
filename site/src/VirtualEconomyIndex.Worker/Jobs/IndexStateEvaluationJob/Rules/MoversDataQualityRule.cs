using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Movers pages (product specification section 3.9): at least <c>IndexationGate:Rules:Movers:MinimumRows</c> eligible rows. The two
/// movers pages of a game carry the game identifier as their entity, so one result covers both: it passes when the gainers and
/// the losers each have that many rows in at least one window of <c>movers_snapshots</c> (which holds only eligible rows).
/// </summary>
internal sealed class MoversDataQualityRule(MySqlDataSource dataSource, IOptions<IndexStateEvaluationJobOptions> options) : IPageDataQualityRule
{
    private const string Statement = """
        SELECT game.identifier,
            COALESCE(MAX(CASE WHEN rows_per_window.direction = 'Gainers' THEN rows_per_window.row_count END), 0),
            COALESCE(MAX(CASE WHEN rows_per_window.direction = 'Losers' THEN rows_per_window.row_count END), 0)
        FROM games AS game
        LEFT JOIN (
            SELECT snapshot.game_identifier, snapshot.direction, snapshot.window_key, COUNT(*) AS row_count
            FROM movers_snapshots AS snapshot
            GROUP BY snapshot.game_identifier, snapshot.direction, snapshot.window_key
        ) AS rows_per_window ON rows_per_window.game_identifier = game.identifier
        WHERE game.identifier > @afterEntityIdentifier
        GROUP BY game.identifier
        ORDER BY game.identifier
        LIMIT @batchSize
        """;

    public string PageType => nameof(Domain.Site.PageType.Movers);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var minimumRows = options.Value.Rules.Movers.MinimumRows;
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            BatchParameters.For(afterEntityIdentifier, batchSize),
            reader => (Identifier: (int)reader.GetInt16(0), Gainers: RuleReader.ReadInt(reader, 1), Losers: RuleReader.ReadInt(reader, 2)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(row => Evaluate(row.Identifier, row.Gainers, row.Losers, minimumRows))];
    }

    internal static PageDataQualityResult Evaluate(int gameIdentifier, int gainerRows, int loserRows, int minimumRows)
    {
        var failures = new List<string>();
        if (gainerRows < minimumRows)
        {
            failures.Add($"{gainerRows} of {minimumRows} gainer rows");
        }

        if (loserRows < minimumRows)
        {
            failures.Add($"{loserRows} of {minimumRows} loser rows");
        }

        return DataQualityCriteria.ToResult(gameIdentifier, failures);
    }
}
