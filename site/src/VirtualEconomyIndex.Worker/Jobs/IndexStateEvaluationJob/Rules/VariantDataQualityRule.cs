using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Variant page (product specification section 3.5): at least <c>IndexationGate:Rules:Variant:MinimumMarketplaces</c> marketplaces
/// with a current price, <c>MinimumHistoryDays</c> days of history and a liquidity score of at least <c>MinimumLiquidityScore</c>.
/// The fourth part of the gate, "parent item <c>Indexable</c>", depends on the state this run gives the item page, so the state
/// step applies it (<see cref="Steps.StateStep"/>); reading the stored item state here would make a second run change rows.
/// </summary>
internal sealed class VariantDataQualityRule(
    MySqlDataSource dataSource,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds) : IPageDataQualityRule
{
    private const string Statement = $"""
        SELECT variant.identifier,
            COALESCE(current_marketplaces.marketplace_count, 0),
            COALESCE(history.day_count, 0),
            release_update.published_at_utc,
            {ClosesSinceRelease},
            reference_price.liquidity_score
        FROM item_variants AS variant
        LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = variant.identifier
        LEFT JOIN ({DataQualitySql.CurrentMarketplaces}) AS current_marketplaces ON current_marketplaces.variant_identifier = variant.identifier
        LEFT JOIN ({DataQualitySql.HistoryDays}) AS history ON history.variant_identifier = variant.identifier
        LEFT JOIN page_index_states AS page ON page.page_type = 'Variant' AND page.entity_identifier = variant.identifier
        {DataQualitySql.ReleaseJoin}
        WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = variant.item_identifier)
        """;

    private const string ClosesSinceRelease = """
        CASE WHEN release_update.identifier IS NULL THEN 0 ELSE (
            SELECT COUNT(*) FROM reference_price_daily AS since_release
            WHERE since_release.variant_identifier = variant.identifier
                AND since_release.close_price IS NOT NULL
                AND since_release.price_date >= DATE(release_update.published_at_utc)
                AND since_release.price_date <= @today) END
        """;

    public string PageType => nameof(Domain.Site.PageType.Variant);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.Variant;
        var parameters = RuleParameters.Create(nowUtc, thresholds, options.Value, rule.MinimumHistoryDays);
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            parameters.AddTo,
            reader => new VariantFacts(
                reader.GetInt32(0),
                RuleReader.ReadInt(reader, 1),
                RuleReader.ReadInt(reader, 2),
                RuleReader.ReadDate(reader, 3),
                RuleReader.ReadInt(reader, 4),
                reader.IsDBNull(5) ? null : RuleReader.ReadInt(reader, 5)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(facts => Evaluate(facts, rule, parameters.Today))];
    }

    internal static PageDataQualityResult Evaluate(VariantFacts facts, VariantRule rule, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(rule);
        var failures = DataQualityCriteria.MarketplaceAndHistoryFailures(
            facts.CurrentMarketplaces, rule.MinimumMarketplaces, facts.ClosesInWindow, rule.MinimumHistoryDays,
            facts.ReleasePublishedOn, facts.ClosesSinceRelease, today);

        if (facts.LiquidityScore is not { } score || score < rule.MinimumLiquidityScore)
        {
            failures.Add($"liquidity score {(facts.LiquidityScore is { } value ? value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "unknown")} below {rule.MinimumLiquidityScore}");
        }

        return DataQualityCriteria.ToResult(facts.VariantIdentifier, failures);
    }
}

/// <summary>What the variant rule reads for one variant.</summary>
internal sealed record VariantFacts(
    int VariantIdentifier,
    int CurrentMarketplaces,
    int ClosesInWindow,
    DateOnly? ReleasePublishedOn,
    int ClosesSinceRelease,
    int? LiquidityScore);
