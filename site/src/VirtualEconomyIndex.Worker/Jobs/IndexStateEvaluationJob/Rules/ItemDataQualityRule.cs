using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Item page (product specification section 3.4, and 3.8 for stickers, agents and charms): the default variant has at least
/// <c>IndexationGate:Rules:Item:MinimumMarketplaces</c> marketplaces with a current price and <c>MinimumHistoryDays</c> days of
/// history, and the item has an image, a known category (the weapon) and a rarity. Items that are containers have a case page
/// instead and are not evaluated.
/// </summary>
internal sealed class ItemDataQualityRule(
    MySqlDataSource dataSource,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds) : IPageDataQualityRule
{
    private const string Statement = $"""
        SELECT item.identifier,
            item.image_source_url IS NOT NULL OR item.image_file_name IS NOT NULL,
            item.category_identifier IS NOT NULL,
            item.rarity_identifier IS NOT NULL,
            item.default_variant_identifier IS NOT NULL,
            COALESCE(current_marketplaces.marketplace_count, 0),
            COALESCE(history.day_count, 0),
            release_update.published_at_utc,
            {ClosesSinceReleaseOfDefaultVariant}
        FROM items AS item
        LEFT JOIN ({DataQualitySql.CurrentMarketplaces}) AS current_marketplaces
            ON current_marketplaces.variant_identifier = item.default_variant_identifier
        LEFT JOIN ({DataQualitySql.HistoryDays}) AS history ON history.variant_identifier = item.default_variant_identifier
        LEFT JOIN page_index_states AS page ON page.page_type = 'Item' AND page.entity_identifier = item.identifier
        {DataQualitySql.ReleaseJoin}
        WHERE NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = item.identifier)
        """;

    private const string ClosesSinceReleaseOfDefaultVariant = """
        CASE WHEN release_update.identifier IS NULL THEN 0 ELSE (
            SELECT COUNT(*) FROM reference_price_daily AS since_release
            WHERE since_release.variant_identifier = item.default_variant_identifier
                AND since_release.close_price IS NOT NULL
                AND since_release.price_date >= DATE(release_update.published_at_utc)
                AND since_release.price_date <= @today) END
        """;

    public string PageType => nameof(Domain.Site.PageType.Item);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.Item;
        var parameters = RuleParameters.Create(nowUtc, thresholds, options.Value, rule.MinimumHistoryDays);
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            parameters.AddTo,
            reader => new ItemFacts(
                reader.GetInt32(0),
                RuleReader.ReadBoolean(reader, 1),
                RuleReader.ReadBoolean(reader, 2),
                RuleReader.ReadBoolean(reader, 3),
                RuleReader.ReadBoolean(reader, 4),
                RuleReader.ReadInt(reader, 5),
                RuleReader.ReadInt(reader, 6),
                RuleReader.ReadDate(reader, 7),
                RuleReader.ReadInt(reader, 8)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(facts => Evaluate(facts, rule, parameters.Today))];
    }

    internal static PageDataQualityResult Evaluate(ItemFacts facts, MarketplaceHistoryRule rule, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(rule);
        var failures = new List<string>();
        if (!facts.HasDefaultVariant)
        {
            failures.Add("no default variant");
        }
        else
        {
            failures.AddRange(DataQualityCriteria.MarketplaceAndHistoryFailures(
                facts.CurrentMarketplaces, rule.MinimumMarketplaces, facts.ClosesInWindow, rule.MinimumHistoryDays,
                facts.ReleasePublishedOn, facts.ClosesSinceRelease, today));
        }

        if (!facts.HasImage)
        {
            failures.Add("no image");
        }

        if (!facts.HasCategory)
        {
            failures.Add("no known weapon or category");
        }

        if (!facts.HasRarity)
        {
            failures.Add("no rarity");
        }

        return DataQualityCriteria.ToResult(facts.ItemIdentifier, failures);
    }
}

/// <summary>What the item rule reads for one item.</summary>
internal sealed record ItemFacts(
    int ItemIdentifier,
    bool HasImage,
    bool HasCategory,
    bool HasRarity,
    bool HasDefaultVariant,
    int CurrentMarketplaces,
    int ClosesInWindow,
    DateOnly? ReleasePublishedOn,
    int ClosesSinceRelease);
