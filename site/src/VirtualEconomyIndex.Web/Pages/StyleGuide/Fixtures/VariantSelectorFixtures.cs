using VirtualEconomyIndex.Web.Components.VariantSelector;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the VariantSelector style guide entry (convention C5 of the DES task file).</summary>
public static class VariantSelectorFixtures
{
    private const string PathPrefix = "/cs2/ak-47-redline/";

    private static readonly VariantExterior[] ExteriorOrder = Enum.GetValues<VariantExterior>();

    /// <summary>The URL of the current variant in the current-variant case: StatTrak, Field-Tested.</summary>
    public static string CurrentVariantUrl { get; } = VariantUrl(VariantQuality.StatTrak, VariantExterior.FieldTested);

    /// <summary>All three qualities with all five exteriors, every variant available.</summary>
    public static IReadOnlyList<VariantCell> AllFifteen { get; } = Build(
        [VariantQuality.Normal, VariantQuality.StatTrak, VariantQuality.Souvenir],
        (_, _) => true,
        (quality, exterior) => BasePrice(quality, exterior));

    /// <summary>Only the Normal quality: the other rows are absent.</summary>
    public static IReadOnlyList<VariantCell> NormalOnly { get; } = Build(
        [VariantQuality.Normal],
        (_, _) => true,
        (quality, exterior) => BasePrice(quality, exterior));

    /// <summary>Normal and StatTrak with some unavailable variants and one available variant without a price.</summary>
    public static IReadOnlyList<VariantCell> UnavailableCells { get; } = Build(
        [VariantQuality.Normal, VariantQuality.StatTrak],
        (quality, exterior) => !(quality == VariantQuality.Normal && exterior == VariantExterior.FactoryNew)
            && !(quality == VariantQuality.StatTrak && exterior is VariantExterior.FactoryNew or VariantExterior.WellWorn),
        (quality, exterior) => quality == VariantQuality.StatTrak && exterior == VariantExterior.BattleScarred
            ? null
            : BasePrice(quality, exterior));

    /// <summary>Normal and StatTrak, shown in the transposed table of narrow screens.</summary>
    public static IReadOnlyList<VariantCell> StackedMobile { get; } = Build(
        [VariantQuality.Normal, VariantQuality.StatTrak],
        (_, _) => true,
        (quality, exterior) => BasePrice(quality, exterior));

    /// <summary>All fifteen variants with a seven-digit price in the first cell.</summary>
    public static IReadOnlyList<VariantCell> SevenDigitPrice { get; } = Build(
        [VariantQuality.Normal, VariantQuality.StatTrak, VariantQuality.Souvenir],
        (_, _) => true,
        (quality, exterior) => quality == VariantQuality.Souvenir && exterior == VariantExterior.FactoryNew
            ? 1234567.89m
            : BasePrice(quality, exterior));

    private static List<VariantCell> Build(
        VariantQuality[] qualities,
        Func<VariantQuality, VariantExterior, bool> isAvailable,
        Func<VariantQuality, VariantExterior, decimal?> priceOf)
    {
        var cells = new List<VariantCell>();
        foreach (var quality in qualities)
        {
            foreach (var exterior in ExteriorOrder)
            {
                cells.Add(new VariantCell(quality, exterior, priceOf(quality, exterior), VariantUrl(quality, exterior), isAvailable(quality, exterior)));
            }
        }

        return cells;
    }

    private static decimal BasePrice(VariantQuality quality, VariantExterior exterior)
    {
        var qualityFactor = quality switch
        {
            VariantQuality.Normal => 1m,
            VariantQuality.StatTrak => 2.4m,
            _ => 3.1m,
        };
        var exteriorPrice = exterior switch
        {
            VariantExterior.FactoryNew => 84.50m,
            VariantExterior.MinimalWear => 51.20m,
            VariantExterior.FieldTested => 31.20m,
            VariantExterior.WellWorn => 27.85m,
            _ => 24.10m,
        };

        return Math.Round(exteriorPrice * qualityFactor, 2);
    }

    private static string VariantUrl(VariantQuality quality, VariantExterior exterior)
    {
        var qualityPart = quality switch
        {
            VariantQuality.StatTrak => "stattrak-",
            VariantQuality.Souvenir => "souvenir-",
            _ => string.Empty,
        };
        var exteriorPart = exterior switch
        {
            VariantExterior.FactoryNew => "factory-new",
            VariantExterior.MinimalWear => "minimal-wear",
            VariantExterior.FieldTested => "field-tested",
            VariantExterior.WellWorn => "well-worn",
            _ => "battle-scarred",
        };

        return PathPrefix + qualityPart + exteriorPart + "/";
    }
}
