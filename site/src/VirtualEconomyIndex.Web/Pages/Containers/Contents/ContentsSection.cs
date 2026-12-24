using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.Contents;

/// <summary>"Contents by rarity" (task WEB-028 step 2, decision TECH-15): a picture grid for each rarity, the rarest first.</summary>
public sealed class ContentsSection(ItemChanceFormatter chanceFormatter, IStringLocalizer<ContentsSection> text, IOptions<CasePageOptions> options) : IPageSection<CasePageContext>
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
        // In a case every item of a rarity has the same chance, which is then said once, beside that of the rarity.
        var chances = tier.Items.Select(item => item.ItemProbability).Distinct().ToList();
        var eachChance = chances is [{ } chance] && tier.Items.Count > 1 ? text["EachChance", chanceFormatter.Format(chance)].Value : null;
        var grade = ItemPageBodyBuilder.ParseRarity(tier.RarityName);
        var items = tier.Items
            .OrderByDescending(item => item.HighestVariantPrice?.Amount ?? -1)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .Select(item => ToCard(gameSlug, grade, item, hasOwnChance: chances.Count > 1))
            .ToList();
        return new ContentsTier(
            tier.RarityName,
            tier.TierProbability is { } probability ? text["Chance", chanceFormatter.Format(probability)].Value : null,
            items.Take(options.Value.ContentsShownPerRarity).ToList(),
            items.Skip(options.Value.ContentsShownPerRarity).ToList(),
            eachChance);
    }

    /// <summary>The card shows the lowest price of the item, and its chance where the items of the rarity differ in it.</summary>
    private ItemGridEntry ToCard(string gameSlug, RarityGrade? grade, ContainerPageItemReadModel item, bool hasOwnChance)
    {
        var lowest = item.LowestVariantPrice?.Amount;

        // An item without any price has no page (state Hidden), so it gets no link.
        return new ItemGridEntry(
            item.Name,
            lowest is null ? null : ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug),
            item.ImageSourceUrl,
            lowest,
            Grade: grade,
            Note: hasOwnChance && item.ItemProbability is { } probability ? text["ItemChance", chanceFormatter.Format(probability)].Value : null);
    }
}

/// <summary>The model of <c>_Contents.cshtml</c>.</summary>
public sealed record ContentsModel(IReadOnlyList<ContentsTier> Tiers);

/// <summary>One rarity with its most valuable items; the rest is behind a link.</summary>
public sealed record ContentsTier(string Name, string? ChanceText, IReadOnlyList<ItemGridEntry> Items, IReadOnlyList<ItemGridEntry> MoreItems, string? EachChanceText = null);
