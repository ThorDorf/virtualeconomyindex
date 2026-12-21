using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>
/// Item list page (product specification section 3.3): a top-level category needs at least
/// <c>IndexationGate:Rules:ItemList:MinimumItemsCategory</c> items that pass the item rule, a weapon list (second level, a path
/// with a slash) <c>MinimumItemsWeapon</c>. A category counts its own items and those of its children. Reads the item results
/// stored earlier in the same run.
/// </summary>
internal sealed class ItemListDataQualityRule(MySqlDataSource dataSource, IOptions<IndexStateEvaluationJobOptions> options) : IPageDataQualityRule
{
    private const string Statement = """
        SELECT category.identifier, LOCATE('/', category.path) > 0,
            (SELECT COUNT(*) FROM items AS item
                JOIN page_index_states AS item_page ON item_page.page_type = 'Item' AND item_page.entity_identifier = item.identifier
                    AND item_page.passes_data_quality = 1
                WHERE item.category_identifier = category.identifier)
            + (SELECT COUNT(*) FROM item_categories AS child
                JOIN items AS item ON item.category_identifier = child.identifier
                JOIN page_index_states AS item_page ON item_page.page_type = 'Item' AND item_page.entity_identifier = item.identifier
                    AND item_page.passes_data_quality = 1
                WHERE child.parent_category_identifier = category.identifier)
        FROM item_categories AS category
        WHERE category.identifier > @afterEntityIdentifier
        ORDER BY category.identifier
        LIMIT @batchSize
        """;

    public string PageType => nameof(Domain.Site.PageType.ItemList);

    public async Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, int afterEntityIdentifier, int batchSize, CancellationToken cancellationToken)
    {
        var rule = options.Value.Rules.ItemList;
        var rows = await RuleReader.ReadAsync(
            dataSource,
            Statement,
            BatchParameters.For(afterEntityIdentifier, batchSize),
            reader => (Identifier: reader.GetInt32(0), IsWeapon: RuleReader.ReadBoolean(reader, 1), PassingCount: RuleReader.ReadInt(reader, 2)),
            cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(row => Evaluate(row.Identifier, row.IsWeapon, row.PassingCount, rule))];
    }

    internal static PageDataQualityResult Evaluate(int categoryIdentifier, bool isWeapon, int passingCount, ItemListRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        var minimum = isWeapon ? rule.MinimumItemsWeapon : rule.MinimumItemsCategory;
        return passingCount >= minimum
            ? DataQualityCriteria.ToResult(categoryIdentifier, [])
            : DataQualityCriteria.ToResult(categoryIdentifier, [$"{passingCount} of {minimum} passing items"]);
    }
}
