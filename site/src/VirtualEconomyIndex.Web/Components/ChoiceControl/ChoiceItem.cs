namespace VirtualEconomyIndex.Web.Components.ChoiceControl;

/// <summary>One choice: a link to the same page with that choice made.</summary>
public sealed record ChoiceItem(string Text, string Url, bool IsCurrent = false);
