using System.Globalization;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Seo.Patterns;

public sealed class ImageAlternativeTextBuilder : IImageAlternativeTextBuilder
{
    private const string DateFormat = "d MMM yyyy";
    private const string PercentFormat = "0.0";
    private const int PercentDecimalDigits = 1;

    private readonly IStringLocalizer<ImageAlternativeTextBuilder> localizer;

    public ImageAlternativeTextBuilder(IStringLocalizer<ImageAlternativeTextBuilder> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    public string ForItem(string itemName, string gameName, string? variantName = null)
    {
        return string.IsNullOrWhiteSpace(variantName)
            ? Format(localizer["Item." + gameName].ResourceNotFound ? "Item" : "Item." + gameName, itemName, gameName)
            : Format("ItemWithVariant", itemName, gameName, variantName);
    }

    public string ForCase(string caseName, string gameName) => Format("Case", caseName, gameName);

    public string ForSparkline(string subject, decimal changePercent)
    {
        var rounded = Math.Round(Math.Abs(changePercent), PercentDecimalDigits, MidpointRounding.AwayFromZero);
        var direction = Format(changePercent >= 0 ? "SparklineRisen" : "SparklineFallen");
        return Format("Sparkline", subject, direction, rounded.ToString(PercentFormat, CultureInfo.InvariantCulture));
    }

    public string ForChart(string subject, DateOnly startDate, DateOnly endDate) =>
        Format(
            "Chart",
            subject,
            startDate.ToString(DateFormat, CultureInfo.InvariantCulture),
            endDate.ToString(DateFormat, CultureInfo.InvariantCulture));

    public string ForMarketplaceLogo(string marketplaceName) => Format("MarketplaceLogo", marketplaceName);

    public string ForDecorativeIcon() => Format("DecorativeIcon");

    private string Format(string key, params object[] arguments)
    {
        var localized = localizer[key];
        if (localized.ResourceNotFound)
        {
            throw new InvalidOperationException($"The resource '{key}' is missing from ImageAlternativeTextBuilder.resx.");
        }

        return arguments.Length == 0 ? localized.Value : string.Format(CultureInfo.InvariantCulture, localized.Value, arguments);
    }
}
