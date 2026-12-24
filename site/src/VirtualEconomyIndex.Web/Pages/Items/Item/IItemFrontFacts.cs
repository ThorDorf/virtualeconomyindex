namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>A section model that knows short facts for the first screen, where other items have the prices of their versions.</summary>
public interface IItemFrontFacts
{
    IReadOnlyList<ItemFrontFact> FrontFacts { get; }
}

/// <summary>One fact, such as "Buy limit" and "70".</summary>
public sealed record ItemFrontFact(string Label, string Value);
