using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Components.IndexCard;

/// <summary>
/// A card for one named index: value, change, sparkline and age (design document section 4.2). The change follows the
/// colour and arrow rules of section 5.6, and the hidden window text is read to screen readers.
/// </summary>
public sealed class IndexCardViewComponent : ViewComponent
{
    private const string ChangeWindowText = " in 24 hours";

    private readonly IStringLocalizer<IndexCardViewComponent> localizer;
    private readonly IDisplayFormatter formatter;

    public IndexCardViewComponent(
        IStringLocalizer<IndexCardViewComponent> localizer,
        IDisplayFormatter formatter)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <summary>Builds the card.</summary>
    /// <param name="name">The name of the index, printed as the link text. Required.</param>
    /// <param name="url">The address of the index page. Required.</param>
    /// <param name="value">The index value, printed with two decimal places. Required.</param>
    /// <param name="changePercent">The change in percent over 24 hours; null prints the missing value. Required.</param>
    /// <param name="points">The 30 daily closes for the sparkline. Required.</param>
    /// <param name="observedAt">When the value was last updated. Required.</param>
    public IViewComponentResult Invoke(
        string name,
        string url,
        decimal value,
        decimal? changePercent,
        IReadOnlyList<decimal> points,
        DateTimeOffset observedAt)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(points);

        var direction = formatter.GetChangeDirection(changePercent);
        var hasChange = direction != ChangeDirection.Missing;

        var model = new IndexCardViewModel(
            Name: name,
            Url: url,
            ValueText: formatter.FormatIndexValue(value),
            HasChange: hasChange,
            ChangeText: hasChange ? formatter.FormatChangePercent(changePercent) : null,
            ChangeClass: hasChange ? direction.ToString().ToLowerInvariant() : null,
            ChangeIcon: hasChange ? direction switch
            {
                ChangeDirection.Gain => IconNames.ArrowUp,
                ChangeDirection.Loss => IconNames.ArrowDown,
                _ => null,
            } : null,
            ChangeWindowText: hasChange ? ChangeWindowText : null,
            MissingChange: formatter.MissingValueHtml(),
            Points: points,
            ObservedAt: observedAt,
            UpdatedPrefix: localizer["Updated"].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/IndexCard/Default.cshtml", model);
    }
}
