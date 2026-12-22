using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Data.Fees;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Marketplace profile (product specification section 3.12): displayed, at least
/// <c>IndexationGate:Rules:Marketplace:MinimumPricedItems</c> items with a current price, fees checked against their source at
/// most <c>MaximumFeeAgeDays</c> ago and a published review. The length of the review is checked when the content is built.
/// </summary>
internal sealed class MarketplaceDataQualityRule(
    MySqlDataSource dataSource,
    IOptions<IndexStateEvaluationJobOptions> options,
    IndexStateEvaluationSharedThresholds thresholds,
    IMarketplaceFeeScheduleProvider feeScheduleProvider) : IPageDataQualityRule
{
    private const string Statement = """
        SELECT marketplace.identifier, marketplace.connector_name, marketplace.is_displayed,
            (SELECT COUNT(*) FROM marketplace_listing_summaries AS summary
                WHERE summary.marketplace_identifier = marketplace.identifier AND summary.lowest_price IS NOT NULL
                    AND summary.last_seen_at_utc >= @currentSinceUtc),
            EXISTS (SELECT 1 FROM content_pages AS review
                WHERE review.content_type = 'MarketplaceProfile' AND review.related_entity_type = 'Marketplace'
                    AND review.related_entity_identifier = marketplace.identifier AND review.is_draft = 0)
        FROM marketplaces AS marketplace
        WHERE marketplace.identifier > @afterEntityIdentifier
        ORDER BY marketplace.identifier
        LIMIT @batchSize
        """;

    public string PageType => nameof(Domain.Site.PageType.Marketplace);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.Marketplace;
        var today = DateOnly.FromDateTime(nowUtc);
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            command =>
            {
                BatchParameters.For(afterEntityIdentifier, batchSize)(command);
                command.Parameters.AddWithValue("@currentSinceUtc", nowUtc.AddMinutes(-thresholds.StaleAfterMinutes));
            },
            reader => (
                Identifier: (int)reader.GetInt16(0),
                ConnectorName: reader.GetString(1),
                IsDisplayed: RuleReader.ReadBoolean(reader, 2),
                PricedItems: RuleReader.ReadInt(reader, 3),
                HasReview: RuleReader.ReadBoolean(reader, 4)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(row =>
        {
            var fees = feeScheduleProvider.Get(row.ConnectorName);
            return Evaluate(
                new MarketplaceFacts(row.Identifier, row.IsDisplayed, row.PricedItems, fees.IsConfirmed ? fees.VerifiedOn : null, row.HasReview),
                rule,
                today);
        })];
    }

    internal static PageDataQualityResult Evaluate(MarketplaceFacts facts, MarketplaceRule rule, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(rule);
        var failures = new List<string>();
        if (!facts.IsDisplayed)
        {
            failures.Add("not displayed");
        }

        if (facts.PricedItems < rule.MinimumPricedItems)
        {
            failures.Add($"{facts.PricedItems} of {rule.MinimumPricedItems} items with a current price");
        }

        if (facts.FeesVerifiedOn is not { } verifiedOn)
        {
            failures.Add("fees not confirmed");
        }
        else if (today.DayNumber - verifiedOn.DayNumber > rule.MaximumFeeAgeDays)
        {
            failures.Add($"fees last checked on {verifiedOn:yyyy-MM-dd}");
        }

        if (!facts.HasReview)
        {
            failures.Add("no published review");
        }

        return DataQualityCriteria.ToResult(facts.Identifier, failures);
    }
}

/// <summary>What the rule reads for one marketplace. <paramref name="FeesVerifiedOn"/> is null while the fees are not confirmed.</summary>
internal sealed record MarketplaceFacts(int Identifier, bool IsDisplayed, int PricedItems, DateOnly? FeesVerifiedOn, bool HasReview);
