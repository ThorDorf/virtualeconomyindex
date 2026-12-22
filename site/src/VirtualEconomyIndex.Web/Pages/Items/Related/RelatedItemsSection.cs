using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>
/// "Related items" (task WEB-023 step 1): items of the same collection, of the same weapon and nearest in price, each
/// group as a grid of cards. The counts are those of the search playbook, section 6.2, in <c>LinkModules:Maximums</c>.
/// "Surprise me" closes the section, also when no related item exists, so no item page is a dead end.
/// </summary>
public sealed class RelatedItemsSection(ILinkModuleBuilder linkModules, IOptions<ItemsRelatedOptions> options, IStringLocalizer<RelatedItemsSection> text) : IPageSection<ItemPageContext>
{
    private const string LinkModulePageType = "Item";

    public int Order => 1200;

    public string PartialPath => "~/Pages/Items/Related/_RelatedItems.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var item = context.Item;
        var groups = new[]
            {
                BuildGroup(item, ItemPageRelatedItemGroup.SameCollection, "SameCollection", CollectionHeading(item)),
                BuildGroup(item, ItemPageRelatedItemGroup.SameCategory, "SameWeapon", CategoryHeading(item)),
                BuildGroup(item, ItemPageRelatedItemGroup.NearestPrice, "SamePriceBand", text["SimilarPriceHeading"].Value),
            }
            .OfType<RelatedItemsGroup>()
            .ToList();

        return ValueTask.FromResult<object?>(new RelatedItemsModel(
            item.Game.Slug,
            text[groups.Count == 0 ? "HeadingWithoutItems" : "Heading"].Value,
            groups));
    }

    private RelatedItemsGroup? BuildGroup(ItemPageReadModel item, ItemPageRelatedItemGroup group, string moduleName, string heading)
    {
        var related = item.RelatedItems
            .Where(candidate => candidate.Group == group && (group != ItemPageRelatedItemGroup.NearestPrice || IsSimilarPrice(item, candidate)))
            .ToDictionary(candidate => ItemPageBodyBuilder.ItemPath(item.Game.Slug, candidate.Slug), StringComparer.Ordinal);

        // The read model holds no item whose page is hidden, so every candidate may be linked.
        var links = linkModules.Build(
            LinkModulePageType,
            moduleName,
            ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug),
            related.Select(candidate => new LinkCandidate(candidate.Value.Name, candidate.Key, IndexState.NoIndex)));

        return links is null ? null : new RelatedItemsGroup(heading, [.. links.Entries.Select(entry => ToCard(entry, related[entry.Path]))]);
    }

    /// <summary>The nearest prices of a small game can be far away; then they are not similar.</summary>
    private bool IsSimilarPrice(ItemPageReadModel item, ItemPageRelatedItemReadModel candidate)
    {
        var price = item.Variants.FirstOrDefault(variant => variant.Identifier == item.DefaultVariantIdentifier)?.ReferencePrice?.Amount;
        var ratio = options.Value.SimilarPriceMaximumRatio;
        return price is not { } own || candidate.ReferencePrice is not { } other || (other.Amount <= own * ratio && other.Amount >= own / ratio);
    }

    private static ItemGridEntry ToCard(LinkModuleEntry entry, ItemPageRelatedItemReadModel related) => new(
        entry.Text,
        entry.Path,
        related.ImageSourceUrl,
        related.ReferencePrice?.Amount,
        related.ChangePercent7Days,
        Grade: ItemPageBodyBuilder.ParseRarity(related.RarityName));

    private string CollectionHeading(ItemPageReadModel item) => item.Collections.Count == 1
        ? text["SameCollectionHeading", item.Collections[0].Name].Value
        : text["SameCollectionsHeading"].Value;

    /// <summary>Names the deepest category, which the breadcrumb holds just before the item itself.</summary>
    private string CategoryHeading(ItemPageReadModel item) => text["SameCategoryHeading", item.Breadcrumb.Count > 1 ? item.Breadcrumb[^2].Name : item.Game.Name].Value;
}
