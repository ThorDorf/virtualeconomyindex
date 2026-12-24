using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Worth;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>
/// "Related items" (task WEB-023 step 1): the item among its likes from cheap to expensive, which also stands as a shelf at the top of the page,
/// then what is made of it and items of the same collection as rows of cards. The counts are those of the search playbook, section 6.2, in <c>LinkModules:Maximums</c>.
/// "Surprise me" closes the section, also when no related item exists, so no item page is a dead end.
/// </summary>
public sealed class RelatedItemsSection(
    ILinkModuleBuilder linkModules,
    IFamousItemsQuery famousItems,
    IStringLocalizer<RelatedItemsSection> text,
    IItemPictureColour pictureColour,
    TradingCardFactory tradingCards,
    IDisplayFormatter formatter,
    EndpointDataSource endpoints,
    IOptions<ItemPageOptions> options) : IPageSection<ItemPageContext>
{
    private const string LinkModulePageType = "Item";

    public int Order => 555;

    public string PartialPath => "~/Pages/Items/Related/_RelatedItems.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var item = context.Item;
        var wording = GameText.WordingOf(item.Game.ShortName, item.Item.AttributesJson);
        var groups = new[]
        {
            BuildGroup(item, ItemPageRelatedItemGroup.MaterialOrProduct, "MaterialsAndProducts", text["MaterialsAndProductsHeading"].Value),
            BuildGroup(item, ItemPageRelatedItemGroup.SameCollection, "SameCollection", CollectionHeading(item)),
        };
        var ladder = BuildLadder(context);
        var shown = groups.OfType<RelatedItemsGroup>().SelectMany(group => group.Items).Select(entry => entry.Url)
            .Concat(ladder?.Steps.Select(step => (string?)step.Url) ?? [])
            .ToHashSet(StringComparer.Ordinal);
        return new RelatedItemsModel(
            item.Game.Slug,
            text.ForGame("Heading", wording),
            text.ForGame("HeadingWithoutItems", wording),
            [.. groups.OfType<RelatedItemsGroup>()],
            ladder,
            BuildMore(context, shown),
            text["Famous", item.Game.ShortName].Value,
            await BuildFamousAsync(item, ladder, cancellationToken));
    }

    /// <summary>Famous items of the game that are not beside this one: something to look at for whoever came out of curiosity.</summary>
    private async Task<IReadOnlyList<ItemShelfEntry>> BuildFamousAsync(ItemPageReadModel item, RelatedItemsLadder? ladder, CancellationToken cancellationToken)
    {
        var beside = (ladder?.Steps ?? []).Select(step => step.Url).Append(ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug)).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. (await famousItems.GetAsync(item.Game.Slug, cancellationToken))
                .Select(famous => new ItemShelfEntry(null, KnownItemName.Of(famous.Name), ItemPageBodyBuilder.ItemPath(item.Game.Slug, famous.Slug), famous.ImageSourceUrl, formatter.FormatPrice(famous.Price), IsCurrent: false))
                .Where(famous => !beside.Contains(famous.Url))
                .Take(options.Value.FamousCount),
        ];
    }

    /// <summary>The related items that are in no other part, as short links: pages that only their likes link to must not lose those links.</summary>
    private List<ChoiceItem> BuildMore(ItemPageContext context, HashSet<string?> shown)
    {
        var item = context.Item;
        var price = context.SelectedVariant?.ReferencePrice?.Amount;
        return
        [
            .. Links(item, ItemPageRelatedItemGroup.SameKind, "SameKind")
                .Concat(Links(item, ItemPageRelatedItemGroup.SimilarName, "SimilarNames"))
                .Concat(Links(item, ItemPageRelatedItemGroup.SameCategory, "SameWeapon"))
                .Concat(Links(item, ItemPageRelatedItemGroup.NearestPrice, "SamePriceBand", candidate => IsSimilarPrice(candidate, price)))
                .Where(link => shown.Add(link.Entry.Path))
                .Select(link => new ChoiceItem(link.Entry.Text, link.Entry.Path)),
        ];
    }

    /// <summary>The nearest relation that has items: the same kind by the data of the game, the same category, a similar name, or at last a similar price.</summary>
    private RelatedItemsLadder? BuildLadder(ItemPageContext context)
    {
        var item = context.Item;
        var price = context.SelectedVariant?.ReferencePrice?.Amount;
        var similar = text["SimilarFromCheapToExpensive"].Value;
        var category = (Group: ItemPageRelatedItemGroup.SameCategory, Module: "SameWeapon", Heading: CategoryName(item) is { } name ? text["FromCheapToExpensive", name].Value : similar);
        var names = (Group: ItemPageRelatedItemGroup.SimilarName, Module: "SimilarNames", Heading: similar);
        var isNameFirst = options.Value.GamesWithSimilarNamesFirst.Contains(item.Game.Slug, StringComparer.Ordinal);
        foreach (var (group, module, heading) in new[]
                 {
                     (ItemPageRelatedItemGroup.SameKind, "SameKind", similar),
                     isNameFirst ? names : category,
                     isNameFirst ? category : names,
                     (ItemPageRelatedItemGroup.NearestPrice, "SamePriceBand", similar),
                 })
        {
            var candidates = Links(item, group, module, candidate => candidate.ReferencePrice is not null && (group != ItemPageRelatedItemGroup.NearestPrice || IsSimilarPrice(candidate, price)));
            if (candidates.Count == 0)
            {
                continue;
            }

            var steps = candidates
                .Select(candidate => (Amount: candidate.Related.ReferencePrice!.Amount, Entry: Step(candidate.Related.Name, candidate.Entry.Path, candidate.Related.ImageSourceUrl, candidate.Related.ReferencePrice.Amount, Card(item.Game.Slug, candidate.Related), isCurrent: false)))
                // Without a price of its own the item stands in the middle.
                .Append((Amount: price ?? candidates.Select(candidate => candidate.Related.ReferencePrice!.Amount).Order().ElementAt(candidates.Count / 2), Entry: Step(item.Item.Name, ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug), item.Item.ImageSourceUrl, price, Card(item.Game.Slug, item), isCurrent: true)))
                .OrderBy(step => step.Amount)
                .Select(step => step.Entry)
                .ToList();
            return new RelatedItemsLadder(heading, steps, All(item));
        }

        return null;
    }

    private ItemShelfEntry Step(string name, string path, string? imageKey, decimal? amount, TradingCardContent? card, bool isCurrent) => new(
        ItemPageBodyModel.KindOf(name),
        ItemPageBodyModel.NameOf(name),
        path,
        imageKey,
        amount is { } known ? formatter.FormatPrice(known) : null,
        isCurrent,
        card);

    private TradingCardContent? Card(string gameSlug, ItemPageRelatedItemReadModel related) =>
        tradingCards.Create(gameSlug, related.AttributesJson, [], itemName: related.Name, imageSourceUrl: related.ImageSourceUrl);

    private TradingCardContent? Card(string gameSlug, ItemPageReadModel item) =>
        tradingCards.Create(gameSlug, item.Item.AttributesJson, [], itemName: item.Item.Name, imageSourceUrl: item.Item.ImageSourceUrl);

    /// <summary>The page of the deepest category that has one, which the breadcrumb holds just before the item itself.</summary>
    private LinkModuleEntry? All(ItemPageReadModel item) =>
        CategoryName(item) is { } name && endpoints.BreadcrumbPath(item.Breadcrumb[^2].Path) is { } path ? new LinkModuleEntry(text["All", name].Value, path) : null;

    private static string? CategoryName(ItemPageReadModel item) => item.Breadcrumb.Count > 1 ? item.Breadcrumb[^2].Name : null;

    /// <summary>The related items of a group that may be linked. The read model holds no item whose page is hidden.</summary>
    private List<(LinkModuleEntry Entry, ItemPageRelatedItemReadModel Related)> Links(ItemPageReadModel item, ItemPageRelatedItemGroup group, string moduleName, Func<ItemPageRelatedItemReadModel, bool>? isWanted = null)
    {
        var related = item.RelatedItems
            .Where(candidate => candidate.Group == group && isWanted?.Invoke(candidate) != false)
            .ToDictionary(candidate => ItemPageBodyBuilder.ItemPath(item.Game.Slug, candidate.Slug), StringComparer.Ordinal);
        var links = linkModules.Build(
            LinkModulePageType,
            moduleName,
            ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug),
            related.Select(candidate => new LinkCandidate(candidate.Value.Name, candidate.Key, IndexState.NoIndex)));
        return links is null ? [] : [.. links.Entries.Select(entry => (entry, related[entry.Path]))];
    }

    private RelatedItemsGroup? BuildGroup(ItemPageReadModel item, ItemPageRelatedItemGroup group, string moduleName, string heading)
    {
        var links = Links(item, group, moduleName);
        if (links.Count == 0)
        {
            return null;
        }

        var cards = links.Select(link => ToPocket(item.Game.Slug, link.Entry.Path, link.Related)).OfType<TradingCardPocket>().ToList();
        return new RelatedItemsGroup(
            heading,
            [.. links.Select(link => ToCard(item.Game.Slug, link.Entry, link.Related))],
            cards.Count == links.Count ? cards : []);
    }

    private TradingCardPocket? ToPocket(string gameSlug, string path, ItemPageRelatedItemReadModel related) =>
        tradingCards.Create(gameSlug, related.AttributesJson, [], path, related.Name, related.ImageSourceUrl) is { } card
            ? new TradingCardPocket(card, related.ReferencePrice?.Amount, related.ChangePercent7Days, Label: card.PictureName)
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
}
