using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Variant page (product specification section 3.5): at least <c>IndexationGate:Rules:Variant:MinimumMarketplaces</c> marketplaces
/// with a current price, <c>MinimumHistoryDays</c> days of history and a liquidity score of at least <c>MinimumLiquidityScore</c>.
/// The only version of an item never passes, because its page repeats the item page.
/// The fourth part of the gate, "parent item <c>Indexable</c>", depends on the state this run gives the item page, so the state
/// step applies it (<see cref="Steps.StateStep"/>); reading the stored item state here would make a second run change rows.
/// </summary>
internal sealed class VariantDataQualityRule(
    MySqlDataSource dataSource,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds) : IPageDataQualityRule
{
    private static readonly string Statement = $"""
        SELECT variant.identifier,
            {DataQualitySql.CurrentMarketplaces("variant.identifier")},
            {DataQualitySql.HistoryDays("variant.identifier")},
            release_update.published_at_utc,
            {DataQualitySql.ClosesSinceRelease("variant.identifier")},
            reference_price.liquidity_score,
            {OnlyVersionOfItem("variant.identifier")}
        FROM item_variants AS variant
        LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = variant.identifier
        LEFT JOIN page_index_states AS page ON page.page_type = 'Variant' AND page.entity_identifier = variant.identifier
        {DataQualitySql.ReleaseJoin}
        WHERE variant.identifier > @afterEntityIdentifier
            AND NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = variant.item_identifier)
        ORDER BY variant.identifier
        LIMIT @batchSize
        """;

    /// <summary>True when the item of the variant has no other variant.</summary>
    internal static string OnlyVersionOfItem(string variantColumn) => $"""
        NOT EXISTS (SELECT 1 FROM item_variants AS own_version
            JOIN item_variants AS other_version ON other_version.item_identifier = own_version.item_identifier AND other_version.identifier <> own_version.identifier
            WHERE own_version.identifier = {variantColumn})
        """;

    public string PageType => nameof(Domain.Site.PageType.Variant);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.Variant;
        var parameters = RuleParameters.Create(nowUtc, thresholds, options.Value, rule.MinimumHistoryDays, afterEntityIdentifier, batchSize);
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
                reader.IsDBNull(5) ? null : RuleReader.ReadInt(reader, 5),
                RuleReader.ReadBoolean(reader, 6)),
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

        if (facts.IsOnlyVersion)
        {
            failures.Add("only version of its item");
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
    int? LiquidityScore,
    bool IsOnlyVersion);
