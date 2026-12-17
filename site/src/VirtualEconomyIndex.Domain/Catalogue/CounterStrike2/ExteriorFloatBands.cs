#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public static class ExteriorFloatBands
{
    public static (decimal Minimum, decimal Maximum) GetBand(Exterior exterior) => exterior switch
    {
        Exterior.FactoryNew => (0.00m, 0.07m),
        Exterior.MinimalWear => (0.07m, 0.15m),
        Exterior.FieldTested => (0.15m, 0.38m),
        Exterior.WellWorn => (0.38m, 0.45m),
        Exterior.BattleScarred => (0.45m, 1.00m),
        _ => throw new ArgumentOutOfRangeException(nameof(exterior), exterior, "Unknown exterior."),
    };

    public static Exterior FromFloat(decimal floatValue)
    {
        if (floatValue is < 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(floatValue), floatValue, "The float must be between 0 and 1.");
        }

        foreach (var exterior in Enum.GetValues<Exterior>())
        {
            if (floatValue < GetBand(exterior).Maximum)
            {
                return exterior;
            }
        }

        return Exterior.BattleScarred;
    }

    public static IReadOnlyList<Exterior> ExteriorsInRange(decimal minimumFloat, decimal maximumFloat)
    {
        if (minimumFloat < 0m || maximumFloat > 1m || minimumFloat > maximumFloat)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumFloat), minimumFloat, "The range must satisfy 0 <= minimum <= maximum <= 1.");
        }

        if (minimumFloat == maximumFloat)
        {
            return [FromFloat(minimumFloat)];
        }

        return Enum.GetValues<Exterior>()
            .Where(exterior =>
            {
                var band = GetBand(exterior);
                return band.Minimum < maximumFloat && band.Maximum > minimumFloat;
            })
            .ToList();
    }

    public static string GetLabel(Exterior exterior) => exterior switch
    {
        Exterior.FactoryNew => "Factory New",
        Exterior.MinimalWear => "Minimal Wear",
        Exterior.FieldTested => "Field-Tested",
        Exterior.WellWorn => "Well-Worn",
        Exterior.BattleScarred => "Battle-Scarred",
        _ => throw new ArgumentOutOfRangeException(nameof(exterior), exterior, "Unknown exterior."),
    };
}
