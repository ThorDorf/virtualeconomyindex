#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public sealed record CounterStrike2VariantAttributes(Exterior? Exterior, bool IsStatTrak, bool IsSouvenir) : IVariantAttributes
{
    public IReadOnlyList<VariantDimensionValue> GetDimensions()
    {
        var dimensions = new List<VariantDimensionValue>(2);

        if (IsSouvenir)
        {
            dimensions.Add(new VariantDimensionValue("quality", "souvenir", "Souvenir", 2));
        }
        else if (IsStatTrak)
        {
            dimensions.Add(new VariantDimensionValue("quality", "stattrak", "StatTrak", 1));
        }
        else
        {
            dimensions.Add(new VariantDimensionValue("quality", "normal", "Normal", 0));
        }

        if (Exterior.HasValue)
        {
            var exterior = Exterior.Value;
            dimensions.Add(new VariantDimensionValue(
                "exterior",
                exterior.ToString(),
                ExteriorFloatBands.GetLabel(exterior),
                (int)exterior));
        }

        return dimensions;
    }

    public string GetVariantLabel()
    {
        var quality = IsSouvenir ? "Souvenir" : IsStatTrak ? "StatTrak" : null;
        string? exteriorLabel = Exterior.HasValue ? ExteriorFloatBands.GetLabel(Exterior.Value) : null;
        var label = string.Join(" ", new[] { quality, exteriorLabel }.Where(part => part is not null));
        return label.Length == 0 ? VariantLabels.Only : label;
    }
}
