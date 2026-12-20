using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Collection page (product specification section 3.7): at least <c>IndexationGate:Rules:Collection:MinimumPassingItemPercent</c>
/// percent of the collection's items pass the item rule. Reads the item results stored earlier in the same run. A collection
/// without items fails.
/// </summary>
internal sealed class CollectionDataQualityRule(MySqlDataSource dataSource, IOptions<IndexStateEvaluationJobOptions> options) : IPageDataQualityRule
{
    private const string Statement = """
        SELECT collection.identifier,
            (SELECT COUNT(*) FROM collection_items AS member WHERE member.collection_identifier = collection.identifier),
            (SELECT COUNT(*) FROM collection_items AS member
                JOIN page_index_states AS item_page ON item_page.page_type = 'Item' AND item_page.entity_identifier = member.item_identifier
                    AND item_page.passes_data_quality = 1
                WHERE member.collection_identifier = collection.identifier)
        FROM collections AS collection
        WHERE collection.identifier > @afterEntityIdentifier
        ORDER BY collection.identifier
        LIMIT @batchSize
        """;

    public string PageType => nameof(Domain.Site.PageType.Collection);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var minimumPercent = options.Value.Rules.Collection.MinimumPassingItemPercent;
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            BatchParameters.For(afterEntityIdentifier, batchSize),
            reader => (Identifier: reader.GetInt32(0), ItemCount: RuleReader.ReadInt(reader, 1), PassingCount: RuleReader.ReadInt(reader, 2)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(row => Evaluate(row.Identifier, row.ItemCount, row.PassingCount, minimumPercent))];
    }

    internal static PageDataQualityResult Evaluate(int collectionIdentifier, int itemCount, int passingCount, int minimumPassingItemPercent)
    {
        if (itemCount == 0)
        {
            return DataQualityCriteria.ToResult(collectionIdentifier, ["no items"]);
        }

        return passingCount * 100L >= (long)minimumPassingItemPercent * itemCount
            ? DataQualityCriteria.ToResult(collectionIdentifier, [])
            : DataQualityCriteria.ToResult(collectionIdentifier, [$"{passingCount} of {itemCount} items pass, {minimumPassingItemPercent} percent needed"]);
    }
}
