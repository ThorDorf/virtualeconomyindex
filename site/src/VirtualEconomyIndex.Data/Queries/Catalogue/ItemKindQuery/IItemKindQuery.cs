namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the priced items of some kinds, for a page that lets visitors choose one of each (EXP-004).</summary>
public interface IItemKindQuery
{
    /// <summary>The items with a served page, a picture and a price whose <c>kind</c> attribute is one of <paramref name="kinds"/>, by descending listed value; empty for an unknown game.</summary>
    Task<IReadOnlyList<ItemKindReadModel>> GetAsync(string gameSlug, IReadOnlyList<string> kinds, CancellationToken cancellationToken);
}
