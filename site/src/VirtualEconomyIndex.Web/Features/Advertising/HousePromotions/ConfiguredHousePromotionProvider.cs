using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;

namespace VirtualEconomyIndex.Web.Features.Advertising.HousePromotions;

/// <summary>
/// Starts at one of the configured promotions by the path of the page and takes the next one for each slot, so every visitor gets the
/// same HTML for a page (decision HOST-2). A page is not offered itself. One instance serves one request.
/// </summary>
public sealed class ConfiguredHousePromotionProvider(
    IOptionsMonitor<HousePromotionOptions> options,
    IConfiguration configuration,
    IStringLocalizer<HousePromotionTexts> text,
    DefaultHousePromotionProvider styleGuidePromotion) : IHousePromotionProvider
{
    private int slotsFilled;

    public HousePromotion GetPromotion(AdvertisingSlotName slot, ViewContext viewContext)
    {
        ArgumentNullException.ThrowIfNull(viewContext);

        if (AdvertisingSlotOverride.From(viewContext.HttpContext) is not null)
        {
            // The style guide shows the component, not what we promote this week.
            return styleGuidePromotion.GetPromotion(slot, viewContext);
        }

        var path = viewContext.HttpContext.Request.Path.Value ?? "/";
        var available = options.CurrentValue.Promotions
            .Where(promotion => promotion.Value.RequiredFeature.Length == 0 || configuration.GetValue<bool>("Features:" + promotion.Value.RequiredFeature))
            .OrderBy(promotion => string.Equals(promotion.Value.ActionUrl, path, StringComparison.OrdinalIgnoreCase))
            .ThenBy(promotion => promotion.Key, StringComparer.Ordinal)
            .ToList();
        var others = available.Count(promotion => !string.Equals(promotion.Value.ActionUrl, path, StringComparison.OrdinalIgnoreCase));

        // Not string.GetHashCode: it differs between starts of the application.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(path));
        var (key, promotion) = available[(hash[0] + slotsFilled++) % Math.Max(1, others)];
        return new HousePromotion(key, text[key + ".Heading"].Value, text[key + ".Text"].Value, text[key + ".Action"].Value, promotion.ActionUrl);
    }
}
