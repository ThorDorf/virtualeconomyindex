using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Wears;

/// <summary>Builds the page of a glossary term that is a wear.</summary>
public sealed class WearPageBuilder(
    IWearPriceQuery wearPriceQuery,
    IOptions<WearPageOptions> options,
    IItemPictureColour pictureColour,
    IStringLocalizer<WearPage> text)
{
    private static readonly string[] Slugs = [.. WearStep.All.Select(wear => wear.Slug)];

    /// <summary>The page, or null for any other term and while the example has no price in this wear.</summary>
    public async Task<WearPage?> BuildAsync(string termSlug, IReadOnlyList<BreadcrumbItem> trail, CancellationToken cancellationToken)
    {
        if (WearStep.All.FirstOrDefault(step => step.Slug == termSlug) is not { } wear)
        {
            return null;
        }

        var settings = options.Value;
        var items = await wearPriceQuery.GetAsync(settings.GameSlug, Slugs, cancellationToken);
        var bySlug = items.ToDictionary(item => item.ItemSlug, StringComparer.Ordinal);
        if (!bySlug.TryGetValue(settings.ExampleItemSlug, out var example) || !example.Prices.ContainsKey(wear.Slug))
        {
            return null;
        }

        var counted = items.Where(item => item.Prices.ContainsKey(wear.Slug) && item.Prices.Values.Max() >= settings.MinimumPrice).ToList();
        var picture = settings.ExamplePictures.GetValueOrDefault(wear.Slug, example.ImageSourceUrl ?? string.Empty);
        var cleaner = WearStep.All.TakeWhile(step => step != wear).LastOrDefault();
        return new WearPage(
            wear,
            WearStep.All,
            trail,
            SkinOf(example),
            picture,
            pictureColour.GetHueStep(example.ImageSourceUrl, settings.GameSlug),
            [.. WearStep.All.Where(step => step != wear).Select(step => DifferenceBetween(counted, wear, step)).OfType<WearDifference>()],
            counted.Count,
            cleaner is null ? null : DearerShare(counted, wear, cleaner),
            [.. settings.ItemSlugs.Where(bySlug.ContainsKey).Select(slug => SkinOf(bySlug[slug])).Where(skin => skin.Path is not null)],
            [.. settings.CategoryPaths],
            settings.GameSlug);
    }

    public string TitleOf(WearPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return text["Title", page.Wear.Label].Value;
    }

    public string DescriptionOf(WearPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return page.PercentOfCleanest is { } percent
            ? text["Description", page.Wear.Label, FloatText(page.Wear.From), FloatText(page.Wear.To), percent].Value
            : text["DescriptionOfCleanest", page.Wear.Label, FloatText(page.Wear.From), FloatText(page.Wear.To)].Value;
    }

    internal static string FloatText(decimal value) => value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The middle one of the differences: a few skins with odd prices do not move it.</summary>
    private WearDifference? DifferenceBetween(IReadOnlyList<WearPriceReadModel> items, WearStep wear, WearStep other)
    {
        var ratios = RatiosOf(items, wear, other);
        return ratios.Count < options.Value.MinimumSkinCount
            ? null
            : new WearDifference(other, Math.Round((ratios[ratios.Count / 2] - 1m) * 100m, 0, MidpointRounding.AwayFromZero));
    }

    private int? DearerShare(IReadOnlyList<WearPriceReadModel> items, WearStep wear, WearStep cleaner)
    {
        var ratios = RatiosOf(items, wear, cleaner);
        return ratios.Count < options.Value.MinimumSkinCount ? null : (int)Math.Round(100m * ratios.Count(ratio => ratio > 1m) / ratios.Count);
    }

    private static List<decimal> RatiosOf(IReadOnlyList<WearPriceReadModel> items, WearStep wear, WearStep other) =>
        [.. items.Where(item => item.Prices.ContainsKey(other.Slug)).Select(item => item.Prices[wear.Slug] / item.Prices[other.Slug]).Order()];

    private static WearSkin SkinOf(WearPriceReadModel item) => new(
        item.ItemName,
        item.ItemPagePath,
        item.ImageSourceUrl,
        [.. Slugs.Select(slug => item.Prices.TryGetValue(slug, out var price) ? price : (decimal?)null)]);
}
