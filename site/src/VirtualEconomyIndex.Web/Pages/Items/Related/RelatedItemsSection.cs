using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>
/// "Related items" (task WEB-023 step 1): what belongs to the item by the data of its game, then items of the same weapon, with a similar
/// name, of the same collection and, last, nearest in price, each group as a row of cards. They follow the prices of this item, so the next item is one tap away. The counts are those of the search playbook, section 6.2, in <c>LinkModules:Maximums</c>.
/// "Surprise me" closes the section, also when no related item exists, so no item page is a dead end.
/// </summary>
public sealed class RelatedItemsSection(
    ILinkModuleBuilder linkModules,
    IStringLocalizer<RelatedItemsSection> text,
    IItemPictureColour pictureColour,
    TradingCardFactory tradingCards,
    IOptions<ItemPageOptions> options) : IPageSection<ItemPageContext>
{
    private const string LinkModulePageType = "Item";

    public int Order => 555;

    public string PartialPath => "~/Pages/Items/Related/_RelatedItems.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var item = context.Item;
        var price = context.SelectedVariant?.ReferencePrice?.Amount;
        var relations = item.RelatedItems
            .Select(related => related.Group)
            .Where(group => group is ItemPageRelatedItemGroup.SameKind or ItemPageRelatedItemGroup.MaterialOrProduct)
            .Distinct()
            .Select(group => group == ItemPageRelatedItemGroup.SameKind
                ? BuildGroup(item, group, "SameKind", text["SameKindHeading"].Value)
                : BuildGroup(item, group, "MaterialsAndProducts", text["MaterialsAndProductsHeading"].Value));
        var category = BuildGroup(item, ItemPageRelatedItemGroup.SameCategory, "SameWeapon", CategoryHeading(item));
        var similarNames = BuildGroup(item, ItemPageRelatedItemGroup.SimilarName, "SimilarNames", text["SimilarNamesHeading"].Value);
        var isNameFirst = options.Value.GamesWithSimilarNamesFirst.Contains(item.Game.Slug, StringComparer.Ordinal);
        var groups = relations
            .Concat(
            [
                isNameFirst ? similarNames : category,
                isNameFirst ? category : similarNames,
                BuildGroup(item, ItemPageRelatedItemGroup.SameCollection, "SameCollection", CollectionHeading(item)),
                BuildGroup(item, ItemPageRelatedItemGroup.NearestPrice, "SamePriceBand", text["SimilarPriceHeading"].Value, candidate => IsSimilarPrice(candidate, price)),
            ])
            .OfType<RelatedItemsGroup>()
            .ToList();

        return ValueTask.FromResult<object?>(new RelatedItemsModel(
            item.Game.Slug,
            text.ForGame("Heading", GameText.WordingOf(item.Game.ShortName, item.Item.AttributesJson)),
            text.ForGame("HeadingWithoutItems", GameText.WordingOf(item.Game.ShortName, item.Item.AttributesJson)),
            groups));
    }

    private RelatedItemsGroup? BuildGroup(ItemPageReadModel item, ItemPageRelatedItemGroup group, string moduleName, string heading, Func<ItemPageRelatedItemReadModel, bool>? isWanted = null)
    {
        var related = item.RelatedItems
            .Where(candidate => candidate.Group == group && isWanted?.Invoke(candidate) != false)
            .ToDictionary(candidate => ItemPageBodyBuilder.ItemPath(item.Game.Slug, candidate.Slug), StringComparer.Ordinal);

        // The read model holds no item whose page is hidden, so every candidate may be linked.
        var links = linkModules.Build(
            LinkModulePageType,
            moduleName,
            ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug),
            related.Select(candidate => new LinkCandidate(candidate.Value.Name, candidate.Key, IndexState.NoIndex)));

        if (links is null)
        {
            return null;
        }

        var cards = links.Entries.Select(entry => ToPocket(item.Game.Slug, entry.Path, related[entry.Path])).OfType<TradingCardPocket>().ToList();
        return new RelatedItemsGroup(
            heading,
            [.. links.Entries.Select(entry => ToCard(item.Game.Slug, entry, related[entry.Path]))],
            cards.Count == links.Entries.Count ? cards : []);
    }

    private TradingCardPocket? ToPocket(string gameSlug, string path, ItemPageRelatedItemReadModel related) =>
        tradingCards.Create(gameSlug, related.AttributesJson, [], path) is { } card
            ? new TradingCardPocket(card, related.ReferencePrice?.Amount, related.ChangePercent7Days)
            : null;

    /// <summary>The nearest price can be many times higher: a small game has few prices, and those of one exchange run from 1 to billions.</summary>
    private bool IsSimilarPrice(ItemPageRelatedItemReadModel candidate, decimal? price) =>
        candidate.ReferencePrice?.Amount is { } other
        && price is { } own
        && other <= own * options.Value.SimilarPriceMaximumRatio
        && own <= other * options.Value.SimilarPriceMaximumRatio;

    private ItemGridEntry ToCard(string gameSlug, LinkModuleEntry entry, ItemPageRelatedItemReadModel related) => new(
        entry.Text,
        entry.Path,
        related.ImageSourceUrl,
        related.ReferencePrice?.Amount,
        related.ChangePercent7Days,
        text["ChangeWindow"].Value,
        Grade: ItemPageBodyBuilder.ParseRarity(related.RarityName),
        Tint: pictureColour.GetHueStep(related.ImageSourceUrl, gameSlug));

    private string CollectionHeading(ItemPageReadModel item) => item.Collections.Count == 1
        ? text["SameCollectionHeading", item.Collections[0].Name].Value
        : text["SameCollectionsHeading"].Value;

    /// <summary>Names the deepest category, which the breadcrumb holds just before the item itself.</summary>
    private string CategoryHeading(ItemPageReadModel item) => text["SameCategoryHeading", item.Breadcrumb.Count > 1 ? item.Breadcrumb[^2].Name : item.Game.Name].Value;
}
