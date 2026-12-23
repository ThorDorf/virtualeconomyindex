using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>Turns items and amounts into the panels of an article.</summary>
public sealed class StoryPanelFactory(
    IItemPageQuery itemPageQuery,
    IContainerPageQuery containerPageQuery,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IStringLocalizer<StoryShortCodesModule> text)
{
    private const int HueSteps = 12;

    /// <summary>The game puts a star before the name of every knife and pair of gloves.</summary>
    private const char KnifeStar = '\u2605';

    /// <summary>From this amount on the cents say nothing.</summary>
    private const decimal WholeAmountStart = 100m;

    /// <summary>The slugs of the ordinary variant of an item, whose label says nothing to a reader.</summary>
    private static readonly string[] OrdinaryVariantSlugs = ["standard", "normal-quality"];

    /// <summary>An item with its price, or null when it has no price now.</summary>
    public async Task<(StoryPanel Panel, decimal Price)?> CreateAsync(string gameSlug, ItemReference reference, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reference);
        var item = await itemPageQuery.GetAsync(gameSlug, reference.ItemSlug, cancellationToken);
        if (item is null || item.FindVariant(reference.VariantSlug) is not { ReferencePrice: { } price } variant)
        {
            return null;
        }

        return (Create(gameSlug, item, variant, price.Amount, await FindPathAsync(item, cancellationToken)), price.Amount);
    }

    /// <summary>One version of an item, by the identifiers a case page gives, or null when it is not served.</summary>
    public async Task<StoryPanel?> CreateAsync(string gameSlug, string itemSlug, int variantIdentifier, decimal price, CancellationToken cancellationToken)
    {
        var item = await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken);
        return item?.Variants.FirstOrDefault(variant => variant.Identifier == variantIdentifier) is { } variant
            ? Create(gameSlug, item, variant, price, await FindPathAsync(item, cancellationToken))
            : null;
    }

    /// <summary>The picture of an item, whether it has a price or not.</summary>
    public async Task<string?> FindPictureAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken) =>
        (await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken))?.Item.ImageSourceUrl;

    public int? Tint(string? imageKey, string gameSlug) => pictureColour.GetHueStep(imageKey, gameSlug);

    /// <summary>Two panels side by side never have the same colour.</summary>
    public static StoryPanelsViewModel Pair(StoryPanel first, StoryPanel second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return new StoryPanelsViewModel([first, first.Tint == second.Tint && second.Tint is { } tint ? second with { Tint = (tint + (HueSteps / 2)) % HueSteps } : second]);
    }

    /// <summary>An amount for a headline: cents only while they matter.</summary>
    public string Money(decimal amount)
    {
        if (Math.Abs(amount) < WholeAmountStart)
        {
            return formatter.FormatPrice(amount);
        }

        var whole = formatter.FormatPrice(Math.Round(amount, 0, MidpointRounding.AwayFromZero));
        var cents = CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator + "00";
        return whole.Replace(cents, string.Empty, StringComparison.Ordinal);
    }

    public string Text(string key, params object[] arguments) => text[key, arguments].Value;

    /// <summary>"AK-47 | Redline" is printed as "Redline" with "AK-47, Field-Tested" below it, and links to the page of that version.</summary>
    private StoryPanel Create(string gameSlug, ItemPageReadModel item, ItemPageVariantReadModel variant, decimal price, string? path)
    {
        var parts = item.Item.Name.TrimStart(KnifeStar, ' ').Split(" | ", 2);
        var isNamed = item.Variants.Count > 1 && !OrdinaryVariantSlugs.Contains(variant.Slug);
        var kind = string.Join(", ", new[] { parts.Length == 2 ? parts[0] : null, isNamed ? variant.Label : null }.OfType<string>());
        return new StoryPanel(
            item.Item.ImageSourceUrl,
            Tint(item.Item.ImageSourceUrl, gameSlug),
            parts[^1],
            kind.Length == 0 ? null : kind,
            Money(price),
            isNamed && path is not null && path.Contains("/items/", StringComparison.Ordinal) ? path + variant.Slug + "/" : path);
    }

    private async Task<string?> FindPathAsync(ItemPageReadModel item, CancellationToken cancellationToken)
    {
        if (item.IndexState != IndexState.Hidden)
        {
            return $"/{item.Game.Slug}/items/{item.Item.Slug}/";
        }

        var container = await containerPageQuery.GetAsync(item.Game.Slug, item.Item.Slug, cancellationToken);
        return container is null || container.IndexState == IndexState.Hidden ? null : $"/{item.Game.Slug}/cases/{item.Item.Slug}/";
    }
}
