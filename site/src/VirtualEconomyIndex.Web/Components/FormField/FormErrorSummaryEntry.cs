namespace VirtualEconomyIndex.Web.Components.FormField;

/// <summary>One line of the error summary.</summary>
/// <param name="TargetIdentifier">The <c>id</c> of the input the line links to, or <c>null</c> for an error of the whole form.</param>
/// <param name="Message">The first error message of the field.</param>
public sealed record FormErrorSummaryEntry(string? TargetIdentifier, string Message);
