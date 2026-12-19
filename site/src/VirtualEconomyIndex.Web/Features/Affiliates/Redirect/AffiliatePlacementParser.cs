namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>Reads the <c>placement</c> query value: one of the six names of plan section 5.2 rule 1, exactly; anything else is <see cref="AffiliatePlacement.Unknown"/>.</summary>
public static class AffiliatePlacementParser
{
    private static readonly Dictionary<string, AffiliatePlacement> Known = Enum.GetValues<AffiliatePlacement>()
        .Where(placement => placement != AffiliatePlacement.Unknown)
        .ToDictionary(placement => placement.ToString(), placement => placement, StringComparer.Ordinal);

    public static AffiliatePlacement Parse(string? value)
    {
        return value is not null && Known.TryGetValue(value, out var placement) ? placement : AffiliatePlacement.Unknown;
    }
}
