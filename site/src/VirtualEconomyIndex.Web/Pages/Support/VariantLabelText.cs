namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>The variant beside an item name, such as "Field-Tested".</summary>
public static class VariantLabelText
{
    /// <summary>The label that the catalogue imports give the plain variant, which every item without conditions has.</summary>
    private const string Plain = "Standard";

    /// <summary>The label, or null when it says nothing: the plain variant is the item itself.</summary>
    public static string? Shown(string? label) => string.IsNullOrWhiteSpace(label) || label == Plain ? null : label;
}
