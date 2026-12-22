using MySqlConnector;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2CaseIndex;

/// <summary>
/// The selection rule of the VEI CS2 Case Index (product specification section 4.2): the default variant of every weapon case
/// that has a close from at least <c>MinimumMarketplaces</c> marketplaces on the as-of date and a close on each of the last
/// <c>MinimumHistoryDays</c> days. All weigh the same. Capsules, packages and terminals are left out by their type.
/// </summary>
public sealed class VeiCs2CaseIndexSelectionRule(MySqlDataSource dataSource, IOptions<VeiCs2CaseIndexRuleOptions> options) : IIndexSelectionRule
{
    /// <summary>The value of <c>SelectionRule</c> in the definition.</summary>
    public const string RuleName = "VeiCs2CaseIndex";

    private const string Statement = """
        SELECT item.default_variant_identifier
        FROM containers AS container
        INNER JOIN items AS item ON item.identifier = container.item_identifier
        INNER JOIN games AS game ON game.identifier = item.game_identifier
        INNER JOIN reference_price_daily AS daily ON daily.variant_identifier = item.default_variant_identifier
        WHERE game.slug = @gameSlug AND container.container_type = @containerType
            AND daily.price_date BETWEEN @firstDate AND @asOfDate AND daily.close_price IS NOT NULL
        GROUP BY item.default_variant_identifier
        HAVING COUNT(*) >= @minimumHistoryDays
            AND MAX(IF(daily.price_date = @asOfDate, daily.marketplace_count, 0)) >= @minimumMarketplaces
        ORDER BY item.default_variant_identifier
        """;

    public string SelectionRuleName => RuleName;

    public async Task<IReadOnlyList<IndexCandidate>> SelectAsync(
        IndexDefinitionOptions definition,
        short indexIdentifier,
        DateOnly asOfDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var rule = options.Value;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = Statement;
        command.Parameters.AddWithValue("@gameSlug", definition.GameSlug);
        command.Parameters.AddWithValue("@containerType", nameof(ContainerType.Case));
        command.Parameters.AddWithValue("@firstDate", asOfDate.AddDays(1 - rule.MinimumHistoryDays).ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@asOfDate", asOfDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@minimumHistoryDays", rule.MinimumHistoryDays);
        command.Parameters.AddWithValue("@minimumMarketplaces", rule.MinimumMarketplaces);

        var candidates = new List<IndexCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            candidates.Add(new IndexCandidate(reader.GetInt32(0), 1m));
        }

        return candidates;
    }
}
