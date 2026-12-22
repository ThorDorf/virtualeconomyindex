using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.ConfiguredItems;

/// <summary>
/// The selection rule of an index with a fixed basket (task EXP-033): the items whose <c>items.source_key</c> is listed under
/// <c>Indexes:Definitions:&lt;IndexSlug&gt;:Rule:Items</c>, all with the same weight. Not tied to a game: the definition names it.
/// </summary>
public sealed class ConfiguredItemsSelectionRule(VirtualEconomyIndexDbContext database, IConfiguration configuration) : IIndexSelectionRule
{
    /// <summary>The value of <c>SelectionRule</c> in a definition.</summary>
    public const string RuleName = "ConfiguredItems";

    public string SelectionRuleName => RuleName;

    public async Task<IReadOnlyList<IndexCandidate>> SelectAsync(
        IndexDefinitionOptions definition,
        short indexIdentifier,
        DateOnly asOfDate,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var sourceKeys = configuration.GetSection($"{IndexDefinitionOptions.SectionPath(definition.Slug)}:Rule:Items").Get<string[]>() ?? [];
        var asOf = asOfDate.ToDateTime(TimeOnly.MinValue);
        var variants = await database.Set<Item>()
            .Where(item => sourceKeys.Contains(item.SourceKey)
                && database.Set<Game>().Any(game => game.Identifier == item.GameIdentifier && game.Slug == definition.GameSlug)
                && item.DefaultVariantIdentifier != null)
            .Select(item => item.DefaultVariantIdentifier!.Value)
            .Order()
            .ToListAsync(cancellationToken);
        var priced = await database.Database
            .SqlQuery<int>($"SELECT variant_identifier AS Value FROM reference_price_daily WHERE price_date = {asOf} AND close_price > 0")
            .Where(variant => variants.Contains(variant))
            .ToListAsync(cancellationToken);

        // An incomplete basket would stay until the next rebalance, so there is none until every item has a price.
        return priced.Count < sourceKeys.Length ? [] : [.. priced.Order().Select(variant => new IndexCandidate(variant, 1m))];
    }
}
