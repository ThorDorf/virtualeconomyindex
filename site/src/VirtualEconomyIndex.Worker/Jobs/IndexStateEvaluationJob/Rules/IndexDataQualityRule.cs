using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Index page (product specification section 3.14): at least <c>IndexationGate:Rules:Index:MinimumDailyCloses</c> daily closes
/// (<c>index_values</c> rows of granularity <c>Daily</c>) and a published methodology page (a <c>content_pages</c> row of type
/// <c>Methodology</c> related to the index that is not a draft).
/// </summary>
internal sealed class IndexDataQualityRule(MySqlDataSource dataSource, IOptions<IndexStateEvaluationJobOptions> options) : IPageDataQualityRule
{
    private const string Statement = """
        SELECT market_index.identifier,
            (SELECT COUNT(*) FROM index_values AS daily_value
                WHERE daily_value.index_identifier = market_index.identifier AND daily_value.granularity = 'Daily'),
            EXISTS (SELECT 1 FROM content_pages AS methodology
                WHERE methodology.content_type = 'Methodology' AND methodology.related_entity_type = 'Index'
                    AND methodology.related_entity_identifier = market_index.identifier AND methodology.is_draft = 0
                    AND methodology.published_on IS NOT NULL)
        FROM indexes AS market_index
        WHERE market_index.identifier > @afterEntityIdentifier
        ORDER BY market_index.identifier
        LIMIT @batchSize
        """;

    public string PageType => nameof(Domain.Site.PageType.Index);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var minimumDailyCloses = options.Value.Rules.Index.MinimumDailyCloses;
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            BatchParameters.For(afterEntityIdentifier, batchSize),
            reader => (Identifier: (int)reader.GetInt16(0), DailyCloses: RuleReader.ReadInt(reader, 1), HasMethodology: RuleReader.ReadBoolean(reader, 2)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(row => Evaluate(row.Identifier, row.DailyCloses, row.HasMethodology, minimumDailyCloses))];
    }

    internal static PageDataQualityResult Evaluate(int indexIdentifier, int dailyCloses, bool hasMethodology, int minimumDailyCloses)
    {
        var failures = new List<string>();
        if (dailyCloses < minimumDailyCloses)
        {
            failures.Add($"{dailyCloses} of {minimumDailyCloses} daily closes");
        }

        if (!hasMethodology)
        {
            failures.Add("no published methodology page");
        }

        return DataQualityCriteria.ToResult(indexIdentifier, failures);
    }
}
