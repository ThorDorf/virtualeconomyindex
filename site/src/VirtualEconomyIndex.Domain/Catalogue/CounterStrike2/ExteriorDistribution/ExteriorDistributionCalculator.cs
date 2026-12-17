#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public static class ExteriorDistributionCalculator
{
    public static IReadOnlyDictionary<Exterior, decimal> Calculate(decimal minimumFloat, decimal maximumFloat, ExteriorDropBands bands)
    {
        var result = new Dictionary<Exterior, decimal>();
        foreach (var (exterior, probability) in CalculateExact(minimumFloat, maximumFloat, bands))
        {
            result[exterior] = Math.Round(probability, 4, MidpointRounding.AwayFromZero);
        }

        return result;
    }

    // Unrounded probabilities, in exterior order, without the exteriors whose probability is 0.
    internal static IReadOnlyList<KeyValuePair<Exterior, decimal>> CalculateExact(decimal minimumFloat, decimal maximumFloat, ExteriorDropBands bands)
    {
        ArgumentNullException.ThrowIfNull(bands);
        if (minimumFloat < 0m || maximumFloat > 1m || minimumFloat >= maximumFloat)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumFloat), minimumFloat, "The range must satisfy 0 <= minimum < maximum <= 1.");
        }

        var span = maximumFloat - minimumFloat;
        var result = new List<KeyValuePair<Exterior, decimal>>();
        foreach (var exterior in Enum.GetValues<Exterior>())
        {
            var floatBand = ExteriorFloatBands.GetBand(exterior);
            var rawLower = Math.Clamp((floatBand.Minimum - minimumFloat) / span, 0m, 1m);
            var rawUpper = Math.Clamp((floatBand.Maximum - minimumFloat) / span, 0m, 1m);

            var probability = 0m;
            foreach (var bandExterior in Enum.GetValues<Exterior>())
            {
                var rawBand = ExteriorFloatBands.GetBand(bandExterior);
                var overlap = Math.Min(rawUpper, rawBand.Maximum) - Math.Max(rawLower, rawBand.Minimum);
                if (overlap > 0m)
                {
                    probability += bands.GetProbability(bandExterior) * overlap / (rawBand.Maximum - rawBand.Minimum);
                }
            }

            if (probability > 0m)
            {
                result.Add(new KeyValuePair<Exterior, decimal>(exterior, probability));
            }
        }

        return result;
    }
}
