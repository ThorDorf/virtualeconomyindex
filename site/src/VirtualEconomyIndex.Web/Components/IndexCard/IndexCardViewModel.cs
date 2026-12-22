using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.IndexCard;

/// <summary>The values the IndexCard markup is written from; every value is resolved by <see cref="IndexCardViewComponent"/>.</summary>
/// <param name="Name">The index name, the link text.</param>
/// <param name="Url">The address of the index page.</param>
/// <param name="ValueText">The formatted index value with two decimal places.</param>
/// <param name="HasChange">Whether a change exists; false prints the missing value.</param>
/// <param name="ChangeText">The signed percentage, or null when there is no change.</param>
/// <param name="ChangeClass">The lower-case direction modifier (<c>gain</c>, <c>loss</c>, <c>neutral</c>), or null.</param>
/// <param name="ChangeIcon">The arrow icon of the change, or null for neutral and missing changes.</param>
/// <param name="ChangeWindowText">The hidden text " in 24 hours", or null.</param>
/// <param name="MissingChange">The em dash with its hidden words, printed when there is no change.</param>
/// <param name="Points">The daily closes for the sparkline.</param>
/// <param name="ObservedAt">When the value was last updated.</param>
/// <param name="UpdatedPrefix">The word printed before the relative time, "Updated".</param>
public sealed record IndexCardViewModel(
    string Name,
    string Url,
    string ValueText,
    bool HasChange,
    string? ChangeText,
    string? ChangeClass,
    string? ChangeIcon,
    string? ChangeWindowText,
    IHtmlContent MissingChange,
    IReadOnlyList<decimal> Points,
    DateTimeOffset ObservedAt,
    string UpdatedPrefix);
