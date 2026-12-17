#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public static class CounterStrike2OutcomeProbabilityBuilder
{
    public static IReadOnlyList<CounterStrike2OutcomeProbability> Build(decimal minimumFloat, decimal maximumFloat, decimal statTrakProbability, ExteriorDropBands bands)
    {
        if (statTrakProbability is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(statTrakProbability), statTrakProbability, "The StatTrak probability must be between 0 and 1.");
        }

        var rows = new List<CounterStrike2OutcomeProbability>();
        foreach (var (exterior, probability) in ExteriorDistributionCalculator.CalculateExact(minimumFloat, maximumFloat, bands))
        {
            rows.Add(new CounterStrike2OutcomeProbability(exterior, false, Round(probability * (1m - statTrakProbability))));
            if (statTrakProbability > 0m)
            {
                rows.Add(new CounterStrike2OutcomeProbability(exterior, true, Round(probability * statTrakProbability)));
            }
        }

        return rows;
    }

    private static decimal Round(decimal value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);
}
