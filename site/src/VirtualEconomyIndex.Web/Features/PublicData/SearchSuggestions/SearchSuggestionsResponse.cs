namespace VirtualEconomyIndex.Web.Features.PublicData.SearchSuggestions;

/// <summary>The body of <c>GET /search/suggestions.json</c> (expected shape of task DES-054, step 2).</summary>
public sealed record SearchSuggestionsResponse(IReadOnlyList<SearchSuggestionGroup> Groups);

/// <summary>One group of suggestions. <see cref="Type"/> is one of <c>items</c>, <c>cases</c>, <c>collections</c>, <c>marketplaces</c>, <c>articles</c>.</summary>
public sealed record SearchSuggestionGroup(string Type, IReadOnlyList<SearchSuggestionOption> Options);

/// <summary>
/// One suggestion. <see cref="ImageUrl"/> and <see cref="PriceText"/> are <c>null</c> when there is none.
/// <see cref="ChangeText"/> is the change over 7 days and <see cref="ChangeDirection"/> one of <c>up</c>, <c>down</c>, <c>flat</c>;
/// both are <c>null</c> without a price or a change. <see cref="Tint"/> is the ground of the picture, as in <c>data-item-tint</c>;
/// <see cref="IsFramed"/> means that the picture is a photograph with its own background.
/// </summary>
public sealed record SearchSuggestionOption(
    string Name,
    string Url,
    string? ImageUrl,
    string? PriceText,
    string? ChangeText = null,
    string? ChangeDirection = null,
    string? GameName = null,
    string? Tint = null,
    bool IsFramed = false);
