using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Case page (product specification section 3.6): the case item's default variant has at least
/// <c>IndexationGate:Rules:Container:MinimumMarketplaces</c> marketplaces with a current price and <c>MinimumHistoryDays</c> days of
/// history, the contents list is not empty, and today's valuation (<c>ContainerValuationJob</c>) has at least
/// <c>MinimumPricedContentPercent</c> percent of content variants priced. That job writes no row for today below its own threshold,
/// so a missing row fails. A container without published odds (capsules, packages) has no expected value to compute and is never
/// valued; there the same share of its items needs a price.
/// </summary>
internal sealed class ContainerDataQualityRule(
    MySqlDataSource dataSource,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds) : IPageDataQualityRule
{
    private static readonly string Statement = $"""
        SELECT container.identifier,
            {DataQualitySql.CurrentMarketplaces("item.default_variant_identifier")},
            {DataQualitySql.HistoryDays("item.default_variant_identifier")},
            release_update.published_at_utc,
            {DataQualitySql.ClosesSinceRelease("item.default_variant_identifier")},
            EXISTS (SELECT 1 FROM container_contents AS content WHERE content.container_identifier = container.identifier),
            CASE WHEN EXISTS (SELECT 1 FROM container_rarity_odds AS odds WHERE odds.container_identifier = container.identifier)
                THEN valuation.priced_content_share
                ELSE (SELECT AVG(EXISTS (SELECT 1 FROM item_variants AS variant
                        JOIN reference_prices AS price ON price.variant_identifier = variant.identifier AND price.price IS NOT NULL
                        WHERE variant.item_identifier = content.item_identifier))
                    FROM container_contents AS content WHERE content.container_identifier = container.identifier)
            END
        FROM containers AS container
        JOIN items AS item ON item.identifier = container.item_identifier
        LEFT JOIN container_valuation_daily AS valuation ON valuation.container_identifier = container.identifier
            AND valuation.valuation_date = @today
        LEFT JOIN page_index_states AS page ON page.page_type = 'Container' AND page.entity_identifier = container.identifier
        {DataQualitySql.ReleaseJoin}
        WHERE container.identifier > @afterEntityIdentifier
        ORDER BY container.identifier
        LIMIT @batchSize
        """;

    public string PageType => nameof(Domain.Site.PageType.Container);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.Container;
        var parameters = RuleParameters.Create(nowUtc, thresholds, options.Value, rule.MinimumHistoryDays, afterEntityIdentifier, batchSize);
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            parameters.AddTo,
            reader => new ContainerFacts(
                reader.GetInt32(0),
                RuleReader.ReadInt(reader, 1),
                RuleReader.ReadInt(reader, 2),
                RuleReader.ReadDate(reader, 3),
                RuleReader.ReadInt(reader, 4),
                RuleReader.ReadBoolean(reader, 5),
                reader.IsDBNull(6) ? null : reader.GetDecimal(6)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(facts => Evaluate(facts, rule, parameters.Today))];
    }

    internal static PageDataQualityResult Evaluate(ContainerFacts facts, ContainerRule rule, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(rule);
        var failures = DataQualityCriteria.MarketplaceAndHistoryFailures(
            facts.CurrentMarketplaces, rule.MinimumMarketplaces, facts.ClosesInWindow, rule.MinimumHistoryDays,
            facts.ReleasePublishedOn, facts.ClosesSinceRelease, today);
        if (!facts.HasContents)
        {
            failures.Add("no contents list");
        }

        if (facts.PricedContentShare is not { } share)
        {
            failures.Add("no valuation today");
        }
        else if (share * 100m < rule.MinimumPricedContentPercent)
        {
            failures.Add($"{share * 100m:0.##} of {rule.MinimumPricedContentPercent} percent of contents priced");
        }

        return DataQualityCriteria.ToResult(facts.ContainerIdentifier, failures);
    }
}

/// <summary>What the container rule reads for one container.</summary>
internal sealed record ContainerFacts(
    int ContainerIdentifier,
    int CurrentMarketplaces,
    int ClosesInWindow,
    DateOnly? ReleasePublishedOn,
    int ClosesSinceRelease,
    bool HasContents,
    decimal? PricedContentShare);
