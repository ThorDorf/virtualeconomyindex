namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The answer of a tool, printed by <c>_ToolAnswer.cshtml</c>: one large value and at most a few numbers behind it.</summary>
/// <param name="Label">What the value is, such as "You receive".</param>
/// <param name="Value">The value as printed, such as "$0.88".</param>
/// <param name="Facts">The numbers behind it. An entry without a value is left out.</param>
/// <param name="Note">One short sentence below the value, or null.</param>
/// <param name="Direction">Above zero for a gain and below zero for a loss, which gives the value its colour. Such a value has a sign in front of it.</param>
/// <param name="ShortLabel">The label where there is one line for it, on the strip of a phone; null for the label itself.</param>
public sealed record ToolAnswer(string Label, string Value, IReadOnlyList<ToolFact> Facts, string? Note = null, int Direction = 0, string? ShortLabel = null);

/// <summary>One number behind the answer.</summary>
/// <param name="Label">What it is.</param>
/// <param name="Value">The number as printed, or null to leave it out.</param>
/// <param name="Direction">Above zero for a gain and below zero for a loss, which gives it its colour.</param>
public sealed record ToolFact(string Label, string? Value, int Direction = 0);
