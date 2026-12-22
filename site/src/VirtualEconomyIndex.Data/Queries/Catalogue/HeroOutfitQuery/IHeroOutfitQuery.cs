namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the complete sets of the heroes of a game, for its hub (EXP-004).</summary>
public interface IHeroOutfitQuery
{
    /// <summary>
    /// Every known set with at least <paramref name="minimumParts"/> parts of which each has a served page, a picture and an offer, the most
    /// expensive first; empty for an unknown game and for a game without heroes.
    /// </summary>
    Task<IReadOnlyList<HeroOutfitReadModel>> GetAsync(string gameSlug, int minimumParts, CancellationToken cancellationToken);
}
