namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>What a page prints of the label of a variant.</summary>
public static class VariantLabels
{
    /// <summary>The label of the variant of an item without qualities and exteriors, such as a case or a key. It tells a reader nothing.</summary>
    public const string Only = "Standard";

    /// <summary>The label to print behind the name of the item; <c>null</c> when the name of the item says it all.</summary>
    public static string? Shown(string? label) => string.IsNullOrWhiteSpace(label) || label == Only ? null : label;
}
