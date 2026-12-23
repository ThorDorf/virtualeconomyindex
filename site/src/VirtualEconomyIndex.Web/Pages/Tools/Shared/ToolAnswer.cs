namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The answer of a tool, printed by <c>_ToolAnswer.cshtml</c>: one large value and at most a few numbers behind it.</summary>
/// <param name="Label">What the value is, such as "You receive".</param>
/// <param name="Value">The value as printed, such as "$0.88".</param>
/// <param name="Facts">The numbers behind it. An entry without a value is left out.</param>
/// <param name="Note">One short sentence below the value, or null.</param>
public sealed record ToolAnswer(string Label, string Value, IReadOnlyList<ToolFact> Facts, string? Note = null);

/// <summary>One number behind the answer.</summary>
public sealed record ToolFact(string Label, string? Value);
