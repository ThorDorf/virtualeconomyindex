namespace VirtualEconomyIndex.Web.Components.ChoiceControl;

/// <summary>The data the choice control view prints.</summary>
public sealed record ChoiceControlViewModel(string Label, IReadOnlyList<ChoiceItem> Items);
