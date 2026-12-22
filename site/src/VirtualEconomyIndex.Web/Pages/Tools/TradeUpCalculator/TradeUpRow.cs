using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>One of the ten rows of the form: the texts as entered and, once found, the item they name.</summary>
public sealed record TradeUpRow(int Number, string Variant, string FloatText, string Price)
{
    public TradeUpContractInputReadModel? Item { get; init; }

    /// <summary>True when the catalogue has the item, also when it cannot go into a contract.</summary>
    public bool IsKnown { get; init; }

    /// <summary>The name of the found variant on the Steam market, or the text as entered.</summary>
    public string DisplayName => Item?.MarketHashName ?? Variant;

    public bool IsEmpty => Variant.Length == 0 && FloatText.Length == 0 && Price.Length == 0;

    public string VariantField => FieldName(Number, "variant");

    public string FloatField => FieldName(Number, "float");

    public string PriceField => FieldName(Number, "price");

    public static string CompactName(int number) => FormattableString.Invariant($"i{number}");

    public static string FieldName(int number, string part) => $"{CompactName(number)}-{part}";
}
