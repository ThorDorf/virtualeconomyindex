using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Components.Stage;

/// <summary>
/// The opening of a page (decision TECH-15): one thing worth looking at on its own coloured ground, with one large number and
/// its line. It works with and without a picture. Two of them inside a <c>div.stage-pair</c> stand side by side, stacked on a phone.
/// </summary>
public sealed class StageViewComponent(IDisplayFormatter formatter, IItemImageUrlProvider imageUrls, IStringLocalizer<StageViewComponent> text) : ViewComponent
{
    /// <summary>Above this many characters the name is set one size smaller.</summary>
    private const int LongNameLength = 26;

    /// <summary>Above this many characters the number, such as "81,799,000,000 gp", gets figures that fit a phone.</summary>
    private const int LongNumberLength = 11;

    /// <summary>The class of a stage whose number is long, or null.</summary>
    public static string? LongNumberClass(string? number) => number?.Length > LongNumberLength ? "item-stage--long-number" : null;

    /// <param name="content">What the stage shows.</param>
    /// <param name="headingLevel">1 for the opening of a page, 2 for a stage further down or inside a pair.</param>
    public IViewComponentResult Invoke(StageContent content, int headingLevel = 1)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(content.Name);
        ArgumentOutOfRangeException.ThrowIfNotEqual(headingLevel is 1 or 2, true, nameof(headingLevel));

        if (content is { Number: not null, ChangePercent: null, HasMeaningfulChange: true } && PeriodChange.Over(content.Points) is { } change)
        {
            content = content with { ChangePercent = change.Percent, ChangeWindow = text[change.Days switch { 1 => "ChangeInOneDay", 365 => "ChangeInYear", _ => "ChangeInDays" }, change.Days.ToString(CultureInfo.InvariantCulture)].Value };
        }

        var hasPicture = imageUrls.HasPicture(content.ImageKey);
        var model = new StageViewModel(
            content with { ImageKey = hasPicture ? content.ImageKey : null },
            headingLevel == 1 ? "h1" : "h2",
            string.Join(' ', new[] { hasPicture || content.Cards is { Count: > 0 } ? "item-stage" : "item-stage item-stage--without-picture", LongNumberClass(content.Number) }.OfType<string>()),
            content.Name.Length + (content.HasSmallKind ? 0 : content.Kind?.Length ?? 0) > LongNameLength ? "item-stage__long-name" : null,
            ItemTintColour.AttributeValue(content.Tint),
            formatter.GetChangeDirection(content.ChangePercent) is ChangeDirection.Missing or ChangeDirection.Neutral ? null : formatter.FormatChangePercent(content.ChangePercent),
            formatter.GetChangeDirection(content.ChangePercent) switch
            {
                ChangeDirection.Gain => IconNames.ArrowUp,
                ChangeDirection.Loss => IconNames.ArrowDown,
                _ => null,
            });

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/Stage/Default.cshtml", model);
    }
}
