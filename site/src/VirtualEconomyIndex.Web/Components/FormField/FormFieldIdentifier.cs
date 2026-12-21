using Microsoft.AspNetCore.Mvc.Rendering;

namespace VirtualEconomyIndex.Web.Components.FormField;

/// <summary>
/// Turns a full field name (for example <c>Input.Threshold</c>) into the <c>id</c> of its input. The field and the error
/// summary both use it, so a summary link always points at the input it names.
/// </summary>
public static class FormFieldIdentifier
{
    /// <summary>The replacement for characters that are not allowed in an <c>id</c>.</summary>
    public const string Replacement = "_";

    /// <summary>Returns the <c>id</c> for <paramref name="fieldName"/>.</summary>
    public static string FromName(string fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        return TagBuilder.CreateSanitizedId(fieldName, Replacement);
    }
}
