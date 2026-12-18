namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>
/// One element with <c>data-style-guide-case</c>: the component page it is on (<c>/style-guide/{PageKebabName}/</c>),
/// the attribute value, and whether it is marked <c>data-style-guide-palette="change"</c>.
/// </summary>
public sealed record StyleGuideCase(string PageKebabName, string CaseName, bool UsesChangePalette);
