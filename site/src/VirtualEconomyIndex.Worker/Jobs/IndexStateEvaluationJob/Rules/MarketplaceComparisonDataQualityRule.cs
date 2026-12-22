using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Comparison of two marketplaces (product specification section 3.13): both are in
/// <c>IndexationGate:Rules:MarketplaceComparison:Marketplaces</c> (never every pair, search playbook section 7.3), both are
/// displayed, and at least <c>MinimumSharedItems</c> items have a current price on both. That both profiles are <c>Indexable</c>
/// is decided by the state step. The entity of a page is the <see cref="MarketplacePairIdentifier"/>.
/// </summary>
internal sealed class MarketplaceComparisonDataQualityRule(
    MySqlDataSource dataSource,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds) : IPageDataQualityRule
{
    private const string MarketplacesStatement = "SELECT identifier, slug, is_displayed FROM marketplaces";

    private const string SharedItemsStatement = """
        SELECT COUNT(*)
        FROM marketplace_listing_summaries AS first_summary
        JOIN marketplace_listing_summaries AS second_summary ON second_summary.variant_identifier = first_summary.variant_identifier
            AND second_summary.marketplace_identifier = @secondMarketplaceIdentifier
        WHERE first_summary.marketplace_identifier = @firstMarketplaceIdentifier
            AND first_summary.lowest_price > 0 AND first_summary.last_seen_at_utc >= @currentSinceUtc
            AND second_summary.lowest_price IS NOT NULL AND second_summary.last_seen_at_utc >= @currentSinceUtc
        """;

    public string PageType => nameof(Domain.Site.PageType.MarketplaceComparison);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.MarketplaceComparison;
        var marketplaces = await RuleReader.ReadAsync(
            dataSource,
            MarketplacesStatement,
            _ => { },
            reader => (Identifier: reader.GetInt16(0), Slug: reader.GetString(1), IsDisplayed: reader.GetBoolean(2)),
            cancellationToken).ConfigureAwait(false);
        var pairs = marketplaces
            .SelectMany(first => marketplaces
                .Where(second => string.CompareOrdinal(first.Slug, second.Slug) < 0)
                .Select(second => (
                    Identifier: MarketplacePairIdentifier.Combine(first.Identifier, second.Identifier),
                    First: first.Identifier,
                    Second: second.Identifier,
                    IsChosen: rule.Marketplaces.Contains(first.Slug, StringComparer.Ordinal) && rule.Marketplaces.Contains(second.Slug, StringComparer.Ordinal),
                    IsDisplayed: first.IsDisplayed && second.IsDisplayed)))
            .Where(pair => pair.Identifier > afterEntityIdentifier)
            .OrderBy(pair => pair.Identifier)
            .Take(batchSize)
            .ToList();

        var results = new List<PageDataQualityResult>(pairs.Count);
        foreach (var pair in pairs)
        {
            // Counting is the expensive part, so only a pair that can pass is counted.
            var sharedItems = pair.IsChosen && pair.IsDisplayed
                ? (await RuleReader.ReadAsync(
                    dataSource,
                    SharedItemsStatement,
                    command =>
                    {
                        command.Parameters.AddWithValue("@firstMarketplaceIdentifier", pair.First);
                        command.Parameters.AddWithValue("@secondMarketplaceIdentifier", pair.Second);
                        command.Parameters.AddWithValue("@currentSinceUtc", nowUtc.AddMinutes(-thresholds.StaleAfterMinutes));
                    },
                    reader => RuleReader.ReadInt(reader, 0),
                    cancellationToken).ConfigureAwait(false))[0]
                : 0;
            results.Add(Evaluate(pair.Identifier, pair.IsChosen, pair.IsDisplayed, sharedItems, rule.MinimumSharedItems));
        }

        return results;
    }

    internal static PageDataQualityResult Evaluate(int pairIdentifier, bool isChosen, bool isDisplayed, int sharedItems, int minimumSharedItems)
    {
        var failures = new List<string>();
        if (!isChosen)
        {
            failures.Add("not a chosen pair");
        }
        else if (!isDisplayed)
        {
            failures.Add("a marketplace is not displayed");
        }
        else if (sharedItems < minimumSharedItems)
        {
            failures.Add($"{sharedItems} of {minimumSharedItems} items priced on both");
        }

        return DataQualityCriteria.ToResult(pairIdentifier, failures);
    }
}
