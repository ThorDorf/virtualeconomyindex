using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Item page (product specification section 3.4, and 3.8 for stickers, agents and charms): the default variant has at least
/// <c>IndexationGate:Rules:Item:MinimumMarketplaces</c> marketplaces with a current price and <c>MinimumHistoryDays</c> days of
/// history, and the item has an image, a known category (the weapon) and, in a game that has rarities, a rarity. Items that are containers have a case page
/// instead and are not evaluated.
/// </summary>
internal sealed class ItemDataQualityRule(
    MySqlDataSource dataSource,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds) : IPageDataQualityRule
{
    private static readonly string Statement = $"""
        SELECT item.identifier,
            COALESCE(item.image_source_url NOT LIKE '{ItemDrawing.Prefix}%', FALSE) OR item.image_file_name IS NOT NULL,
            item.category_identifier IS NOT NULL,
            item.rarity_identifier IS NOT NULL OR NOT EXISTS (SELECT 1 FROM rarities AS rarity WHERE rarity.game_identifier = item.game_identifier),
            item.default_variant_identifier IS NOT NULL,
            {DataQualitySql.CurrentMarketplaces("item.default_variant_identifier")},
            {DataQualitySql.HistoryDays("item.default_variant_identifier")},
            release_update.published_at_utc,
            {DataQualitySql.ClosesSinceRelease("item.default_variant_identifier")}
        FROM items AS item
        LEFT JOIN page_index_states AS page ON page.page_type = 'Item' AND page.entity_identifier = item.identifier
        {DataQualitySql.ReleaseJoin}
        WHERE item.identifier > @afterEntityIdentifier
            AND NOT EXISTS (SELECT 1 FROM containers AS container WHERE container.item_identifier = item.identifier)
        ORDER BY item.identifier
        LIMIT @batchSize
        """;

    public string PageType => nameof(Domain.Site.PageType.Item);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.Item;
        var parameters = RuleParameters.Create(nowUtc, thresholds, options.Value, rule.MinimumHistoryDays, afterEntityIdentifier, batchSize);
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
