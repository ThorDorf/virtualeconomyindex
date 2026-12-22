namespace VirtualEconomyIndex.Web.Components.SentenceMenu;

/// <summary>The data the sentence menu view prints.</summary>
public sealed record SentenceMenuViewModel(string Text, string Label, IReadOnlyList<SentenceMenuItem> Items);
