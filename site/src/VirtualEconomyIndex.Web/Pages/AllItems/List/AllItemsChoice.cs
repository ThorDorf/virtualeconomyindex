namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>One choice that narrows the list down, as a link.</summary>
/// <param name="Text">What it shows.</param>
/// <param name="Url">The list with this choice made and the others kept.</param>
/// <param name="CountText">How many items that is.</param>
/// <param name="IsCurrent">Whether it is made now.</param>
/// <param name="IsEmpty">Whether nothing is left behind it; then it is no link.</param>
public sealed record AllItemsChoice(string Text, string Url, string CountText, bool IsCurrent, bool IsEmpty);
