namespace VirtualEconomyIndex.Web.Components.SearchBox;

/// <summary>The data the search box view prints.</summary>
public sealed record SearchBoxViewModel(
    string Identifier,
    string? Query,
    string InputLabel,
    string Placeholder,
    string SubmitLabel,
    string? GameSlug);
