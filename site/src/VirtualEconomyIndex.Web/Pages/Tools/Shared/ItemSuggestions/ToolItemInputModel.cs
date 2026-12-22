namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

/// <summary>
/// The model of <c>_ToolItemInput.cshtml</c>. <see cref="Name"/> is the query string name and the field name,
/// <see cref="Label"/> the visible label (already localised by the page), <see cref="Value"/> the current text,
/// <see cref="FillsName"/> says that a picked suggestion fills in the name instead of the slug, for a page that reads names, and
/// <see cref="Kind"/> one of <see cref="ToolItemSuggestionKind"/>, <see cref="ErrorMessage"/> the message of the field when it is bad.
/// </summary>
public sealed record ToolItemInputModel(
    string GameSlug,
    string Name,
    string Label,
    string? Value,
    string Kind = ToolItemSuggestionKind.Items,
    string? ErrorMessage = null,
    string? HelpText = null,
    bool FillsName = false);
