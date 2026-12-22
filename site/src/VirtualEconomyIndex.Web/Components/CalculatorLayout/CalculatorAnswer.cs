namespace VirtualEconomyIndex.Web.Components.CalculatorLayout;

/// <summary>The answer of a calculator, printed by <c>Pages/Shared/_CalculatorAnswer.cshtml</c>: one large value and the few numbers behind it.</summary>
/// <param name="Label">What the value is, such as "Seller receives".</param>
/// <param name="Value">The value as printed, such as "$0.88".</param>
/// <param name="Facts">The numbers behind it. An entry without a value is left out.</param>
/// <param name="Note">One sentence below the value, or null.</param>
public sealed record CalculatorAnswer(string Label, string Value, IReadOnlyList<CalculatorFact> Facts, string? Note = null);

/// <summary>One number behind the answer.</summary>
public sealed record CalculatorFact(string Label, string? Value, string? Note = null);
