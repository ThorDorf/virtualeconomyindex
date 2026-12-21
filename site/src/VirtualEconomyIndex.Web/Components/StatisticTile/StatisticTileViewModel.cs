using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Components.StatisticTile;

/// <summary>
/// The values the StatisticTile markup is written from; every value is resolved by <see cref="StatisticTileViewComponent"/>.
/// A null value means the markup line is not written.
/// </summary>
/// <param name="Label">The name of the statistic.</param>
/// <param name="Value">The formatted value, or null when the value is missing.</param>
/// <param name="MissingValue">The missing-value markup, or null when the value is present.</param>
/// <param name="FullValue">The <c>title</c> of the value, or null.</param>
/// <param name="ChangeText">The signed change, for example <c>+4.1%</c>, or null when there is no change line.</param>
/// <param name="ChangeDirectionClass">The class modifier of the change: <c>gain</c>, <c>loss</c> or <c>neutral</c>.</param>
/// <param name="ChangeIconName">The arrow icon name, or null for a neutral change.</param>
/// <param name="ObservedAt">When the value was observed, or null.</param>
/// <param name="MethodologyUrl">The methodology link target, or null when there is no link.</param>
/// <param name="MethodologyLabel">The accessible name of the methodology link, or null.</param>
/// <param name="MethodologyLinkText">The visible text of the methodology link.</param>
/// <param name="Note">Extra text under the value, or null.</param>
public sealed record StatisticTileViewModel(
    string Label,
    string? Value,
    IHtmlContent? MissingValue,
    string? FullValue,
    string? ChangeText,
    string? ChangeDirectionClass,
    string? ChangeIconName,
    DateTimeOffset? ObservedAt,
    string? MethodologyUrl,
    string? MethodologyLabel,
    string MethodologyLinkText,
    string? Note);
