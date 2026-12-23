namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>The model of a section that knows what a player wants to do with the item; its buttons stand on the first screen when no shop sells the item.</summary>
public interface IItemFrontActions
{
    IReadOnlyList<ItemFrontAction> FrontActions { get; }
}

/// <summary>One button of the first screen.</summary>
/// <param name="Text">What it says, with the amount.</param>
/// <param name="Note">The smaller line below it.</param>
/// <param name="HeadingIdentifier">The heading of the section it leads to.</param>
public sealed record ItemFrontAction(string Text, string Note, string HeadingIdentifier);
