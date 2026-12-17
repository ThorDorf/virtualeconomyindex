#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public static class DefaultVariantSelector
{
    public static int? SelectDefault(IReadOnlyList<DefaultVariantCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        if (candidates.Count == 0)
        {
            return null;
        }

        var normalCandidates = candidates
            .Where(candidate => !candidate.Attributes.IsStatTrak && !candidate.Attributes.IsSouvenir)
            .ToList();
        var pool = normalCandidates.Count > 0 ? normalCandidates : candidates;

        return pool
            .OrderByDescending(candidate => candidate.LiquidityScore ?? -1)
            .ThenBy(candidate => GetTieBreakRank(candidate.Attributes.Exterior))
            .ThenBy(candidate => candidate.VariantIdentifier)
            .First()
            .VariantIdentifier;
    }

    private static int GetTieBreakRank(Exterior? exterior) => exterior switch
    {
        Exterior.FieldTested => 0,
        Exterior.MinimalWear => 1,
        Exterior.FactoryNew => 2,
        Exterior.WellWorn => 3,
        Exterior.BattleScarred => 4,
        _ => 5,
    };
}
