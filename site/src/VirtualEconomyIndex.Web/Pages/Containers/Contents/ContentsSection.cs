using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.Contents;

/// <summary>"Contents by rarity" (task WEB-028 step 2, decision TECH-15): a picture grid for each rarity, the rarest first.</summary>
public sealed class ContentsSection(IDisplayFormatter formatter, ItemChanceFormatter chanceFormatter, IStringLocalizer<ContentsSection> text, IOptions<CasePageOptions> options) : IPageSection<CasePageContext>
{
    /// <summary>Directly under the opening of the page: the contents are what visitors come for.</summary>
    public int Order => 300;

    public string PartialPath => "~/Pages/Containers/Contents/_Contents.cshtml";

    public ValueTask<object?> BuildModelAsync(CasePageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var gameSlug = context.Container.Game.Slug;
        var tiers = context.Container.Tiers
            .Where(tier => tier.Items.Count > 0)
            .Reverse()
            .Select(tier => ToTier(gameSlug, tier))
            .ToList();

        return ValueTask.FromResult<object?>(tiers.Count == 0 ? null : new ContentsModel(tiers));
    }

    private ContentsTier ToTier(string gameSlug, ContainerPageTierReadModel tier)
    {
        var items = tier.Items
            .OrderByDescending(item => item.HighestVariantPrice?.Amount ?? -1)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .Select(item => ToItem(gameSlug, item))
            .ToList();
        return new ContentsTier(
            tier.RarityName,
            tier.TierProbability is { } probability ? text["Chance", chanceFormatter.Format(probability)].Value : null,
            items.Take(options.Value.ContentsShownPerRarity).ToList(),
            items.Skip(options.Value.ContentsShownPerRarity).ToList());
    }

    private ContentsItem ToItem(string gameSlug, ContainerPageItemReadModel item)
    {
        string? priceText = null;
        if (item is { LowestVariantPrice: { } lowest, HighestVariantPrice: { } highest })
        {
            priceText = lowest.Amount == highest.Amount
                ? formatter.FormatPrice(lowest.Amount)
                : text["PriceRange", formatter.FormatPrice(lowest.Amount), formatter.FormatPrice(highest.Amount)].Value;
        }

        // An item without any price has no page (state Hidden), so it gets no link.
        return new ContentsItem(item.Name, priceText is null ? null : ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug), item.ImageSourceUrl, priceText, item.ItemProbability is { } probability ? text["ItemChance", chanceFormatter.Format(probability)].Value : null);
    }
}

/// <summary>The model of <c>_Contents.cshtml</c>.</summary>
public sealed record ContentsModel(IReadOnlyList<ContentsTier> Tiers);

/// <summary>One rarity with its most valuable items; the rest is behind a link.</summary>
public sealed record ContentsTier(string Name, string? ChanceText, IReadOnlyList<ContentsItem> Items, IReadOnlyList<ContentsItem> MoreItems);

/// <summary>One item of the case; <see cref="Path"/> and <see cref="PriceText"/> are null when it has no price, <see cref="ChanceText"/> when its chance is not known.</summary>
public sealed record ContentsItem(string Name, string? Path, string? ImageSourceUrl, string? PriceText, string? ChanceText);
