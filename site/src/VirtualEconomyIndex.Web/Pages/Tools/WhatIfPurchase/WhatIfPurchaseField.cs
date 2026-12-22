namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>The model of <c>_WhatIfPurchaseField.cshtml</c>: a required text or date field; the FormField component has no date type.</summary>
public sealed record WhatIfPurchaseField(
    string Name,
    string InputType,
    string Label,
    string? Value,
    string Help,
    string? Error,
    string? Minimum = null,
    string? Maximum = null);
