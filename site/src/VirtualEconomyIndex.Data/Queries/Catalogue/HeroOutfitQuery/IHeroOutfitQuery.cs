namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the complete sets of the heroes of a game, for its hub (EXP-004).</summary>
public interface IHeroOutfitQuery
{
    /// <summary>
    /// Every known set with at least <paramref name="minimumParts"/> parts of which each has a served page, a picture and an offer: those
    /// also sold as one item first, each group by descending total. A set whose parts
    /// cost more than <paramref name="maximumTotalToWholeSet"/> times the whole holds an offer nobody would take, and is left out. Empty for an unknown game and for a game without heroes.
    /// </summary>
    Task<IReadOnlyList<HeroOutfitReadModel>> GetAsync(string gameSlug, int minimumParts, decimal maximumTotalToWholeSet, CancellationToken cancellationToken);
}
