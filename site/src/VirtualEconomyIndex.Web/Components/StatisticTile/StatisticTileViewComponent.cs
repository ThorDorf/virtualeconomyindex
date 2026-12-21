using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.StatisticTile;

/// <summary>
/// A labelled figure of a statistic grid (design document section 4.1). The caller passes the value already formatted,
/// except that an empty value is printed as the missing-value em dash (section 5.5). A change is formatted and coloured
/// by its rounded direction (section 5.6). The tile must sit inside a <c>dl.statistic-grid</c>.
/// </summary>
public sealed class StatisticTileViewComponent : ViewComponent
{
    private readonly IStringLocalizer<StatisticTileViewComponent> localizer;
    private readonly IDisplayFormatter formatter;

    public StatisticTileViewComponent(IStringLocalizer<StatisticTileViewComponent> localizer, IDisplayFormatter formatter)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <summary>Renders the tile.</summary>
    /// <param name="label">The name of the statistic. Required.</param>
    /// <param name="value">The value, already formatted; empty or blank prints the missing-value em dash. Required.</param>
    /// <param name="fullValue">The unabbreviated value, written as the <c>title</c> of the value when the value is compact.</param>
    /// <param name="changePercent">The change in percent; no change line when null.</param>
    /// <param name="observedAt">When the value was observed; written as a relative time when given.</param>
    /// <param name="methodologyUrl">The page that explains the statistic; adds a methodology link when given.</param>
    /// <param name="note">Extra text under the value, for example a date for an all-time high.</param>
    public IViewComponentResult Invoke(
        string label,
        string value,
        string? fullValue = null,
        decimal? changePercent = null,
        DateTimeOffset? observedAt = null,
        string? methodologyUrl = null,
        string? note = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);

        var isValueMissing = string.IsNullOrWhiteSpace(value);
        var missingValue = isValueMissing ? formatter.MissingValueHtml() : null;

        string? changeText = null;
        string? changeDirectionClass = null;
        string? changeIconName = null;
        if (changePercent is { } change)
        {
            changeText = formatter.FormatChangePercent(change);
            switch (formatter.GetChangeDirection(change))
            {
                case ChangeDirection.Gain:
                    changeDirectionClass = "gain";
                    changeIconName = IconNames.ArrowUp;
                    break;
                case ChangeDirection.Loss:
                    changeDirectionClass = "loss";
                    changeIconName = IconNames.ArrowDown;
                    break;
                default:
                    changeDirectionClass = "neutral";
                    break;
            }
        }

        var hasMethodologyLink = !string.IsNullOrWhiteSpace(methodologyUrl);
        var model = new StatisticTileViewModel(
            Label: label,
            Value: isValueMissing ? null : value,
            MissingValue: missingValue,
            FullValue: string.IsNullOrWhiteSpace(fullValue) ? null : fullValue,
            ChangeText: changeText,
            ChangeDirectionClass: changeDirectionClass,
            ChangeIconName: changeIconName,
            ObservedAt: observedAt,
            MethodologyUrl: hasMethodologyLink ? methodologyUrl : null,
            MethodologyLabel: hasMethodologyLink ? localizer["HowWeCalculate", label].Value : null,
            MethodologyLinkText: localizer["MethodologyLinkText"].Value,
            Note: string.IsNullOrWhiteSpace(note) ? null : note);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/StatisticTile/Default.cshtml", model);
    }
}
