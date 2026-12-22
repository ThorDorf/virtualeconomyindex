namespace VirtualEconomyIndex.Web.Components.ChoiceControl;

/// <summary>One choice: a link to the same page with that choice made. <paramref name="Relation"/> is the <c>rel</c> value, such as "nofollow" for an order of a list.</summary>
public sealed record ChoiceItem(string Text, string Url, bool IsCurrent = false, string? Relation = null);
