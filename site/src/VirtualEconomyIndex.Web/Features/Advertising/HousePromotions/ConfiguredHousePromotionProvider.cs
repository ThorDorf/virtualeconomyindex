using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;

namespace VirtualEconomyIndex.Web.Features.Advertising.HousePromotions;

/// <summary>
/// Picks one of the configured promotions by the path of the page and the slot, so every visitor gets the same HTML for a page
/// (decision HOST-2). A page is not offered itself.
/// </summary>
public sealed class ConfiguredHousePromotionProvider(
    IOptionsMonitor<HousePromotionOptions> options,
    IConfiguration configuration,
    IStringLocalizer<HousePromotionTexts> text) : IHousePromotionProvider
{
    public HousePromotion GetPromotion(AdvertisingSlotName slot, ViewContext viewContext)
    {
        ArgumentNullException.ThrowIfNull(viewContext);

        var path = viewContext.HttpContext.Request.Path.Value ?? "/";
        var available = options.CurrentValue.Promotions
            .Where(promotion => promotion.Value.RequiredFeature.Length == 0 || configuration.GetValue<bool>("Features:" + promotion.Value.RequiredFeature))
            .OrderBy(promotion => string.Equals(promotion.Value.ActionUrl, path, StringComparison.OrdinalIgnoreCase))
            .ThenBy(promotion => promotion.Key, StringComparer.Ordinal)
            .ToList();
        var others = available.Count(promotion => !string.Equals(promotion.Value.ActionUrl, path, StringComparison.OrdinalIgnoreCase));

        // Not string.GetHashCode: it differs between starts of the application.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{path}|{slot}"));
        var (key, promotion) = available[hash[0] % Math.Max(1, others)];
        return new HousePromotion(key, text[key + ".Heading"].Value, text[key + ".Text"].Value, text[key + ".Action"].Value, promotion.ActionUrl);
    }
}
