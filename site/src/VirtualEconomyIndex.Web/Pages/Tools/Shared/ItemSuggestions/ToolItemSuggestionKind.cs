namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

/// <summary>The <c>kind</c> query value of the suggestions endpoint and the <c>data-kind</c> of the input.</summary>
public static class ToolItemSuggestionKind
{
    public const string Items = "items";
    public const string Variants = "variants";
    public const string Cases = "cases";

    public static bool TryParse(string? value, out string kind)
    {
        kind = string.IsNullOrEmpty(value) ? Items : value;
        return kind is Items or Variants or Cases;
    }
}
