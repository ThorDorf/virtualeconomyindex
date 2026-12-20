namespace VirtualEconomyIndex.Web.Components.FormField;

/// <summary>The kind of value a <see cref="FormFieldViewComponent"/> collects (design document section 4.7).</summary>
public enum FormFieldType
{
    /// <summary>Free text: <c>type="text"</c>.</summary>
    Text,

    /// <summary>An email address: <c>type="email"</c> with <c>autocomplete="email"</c>.</summary>
    Email,

    /// <summary>A decimal number: <c>type="text"</c> with <c>inputmode="decimal"</c> and the class <c>numeric</c>.</summary>
    Number,

    /// <summary>A web address: <c>type="url"</c>.</summary>
    Url,
}
