using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.RarityBadge;

/// <summary>
/// A rarity grade as a colour swatch plus its text label (design document section 4.1). With a quality other than
/// <see cref="ItemQuality.None"/> a second swatch and the quality label follow inside the same badge.
/// </summary>
public sealed class RarityBadgeViewComponent : ViewComponent
{
    private readonly IStringLocalizer<RarityBadgeViewComponent> localizer;

    public RarityBadgeViewComponent(IStringLocalizer<RarityBadgeViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Builds the badge.</summary>
    /// <param name="grade">The rarity grade. Required.</param>
    /// <param name="quality">The item quality; <see cref="ItemQuality.None"/> by default.</param>
    public IViewComponentResult Invoke(RarityGrade grade, ItemQuality quality = ItemQuality.None)
    {
        var hasQuality = quality != ItemQuality.None;

        var model = new RarityBadgeViewModel(
            localizer[grade.ToString()].Value,
            RarityTokens.GetColourToken(grade),
            hasQuality ? localizer[quality.ToString()].Value : null,
            hasQuality ? RarityTokens.GetColourToken(quality) : null);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/RarityBadge/Default.cshtml", model);
    }
}
