#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public sealed record ExteriorDropBands(decimal FactoryNew, decimal MinimalWear, decimal FieldTested, decimal WellWorn, decimal BattleScarred)
{
    public static ExteriorDropBands Default { get; } = new(0.03m, 0.24m, 0.33m, 0.24m, 0.16m);

    // The initializer runs when the record is constructed and rejects values that do not form a distribution.
    public decimal FactoryNew { get; init; } = Validate(FactoryNew, MinimalWear, FieldTested, WellWorn, BattleScarred);

    public decimal GetProbability(Exterior exterior) => exterior switch
    {
        Exterior.FactoryNew => FactoryNew,
        Exterior.MinimalWear => MinimalWear,
        Exterior.FieldTested => FieldTested,
        Exterior.WellWorn => WellWorn,
        Exterior.BattleScarred => BattleScarred,
        _ => throw new ArgumentOutOfRangeException(nameof(exterior), exterior, "Unknown exterior."),
    };

    private static decimal Validate(decimal factoryNew, decimal minimalWear, decimal fieldTested, decimal wellWorn, decimal battleScarred)
    {
        foreach (var value in new[] { factoryNew, minimalWear, fieldTested, wellWorn, battleScarred })
        {
            if (value < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(factoryNew), value, "A band probability cannot be negative.");
            }
        }

        var sum = factoryNew + minimalWear + fieldTested + wellWorn + battleScarred;
        if (sum != 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(factoryNew), sum, "The five band probabilities must sum to 1.");
        }

        return factoryNew;
    }
}
