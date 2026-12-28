namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>What a page prints of the label of a variant.</summary>
public static class VariantLabels
{
    /// <summary>The label of the variant of an item without qualities and exteriors, such as a case or a key. It tells a reader nothing.</summary>
    public const string Only = "Standard";

    /// <summary>The quality of an item that is not of high quality, in Final Fantasy XIV.</summary>
    public const string Ordinary = "Normal quality";

    /// <summary>The label to print behind the name of the item; <c>null</c> when the name of the item says it all.</summary>
    public static string? Shown(string? label) => string.IsNullOrWhiteSpace(label) || label == Only ? null : label;

    /// <summary>The label under a picture in a list: <c>null</c> also for the quality nearly every item of the game has, which tells a player nothing.</summary>
    public static string? Telling(string? label) => label == Ordinary ? null : Shown(label);
}
