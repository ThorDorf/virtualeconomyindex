using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.Collections.List;

/// <summary>The collection list <c>/{game}/collections/</c> (task WEB-030): every collection on one page.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class CollectionListModel(
    ICollectionListQuery collectionListQuery,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<CollectionListModel> text) : PublicPageModel
{
    /// <summary>The first is the order of the read model and of the bare URL.</summary>
    private static readonly IReadOnlyList<SortChoice> Choices =
    [
        new("released", "descending", "SortReleased"),
        new("name", "ascending", "SortName"),
        new("items", "descending", "SortItems"),
        new("value", "descending", "SortValue"),
    ];

    public CollectionListReadModel Read { get; private set; } = null!;

    public IReadOnlyList<CollectionListCollectionReadModel> Collections { get; private set; } = [];

    public ListSort Sort { get; private set; } = null!;

    /// <summary>The opening: the dearest collection to complete, by the picture of its dearest item.</summary>
    public StageContent Stage { get; private set; } = null!;

    /// <summary>The collections as cards, each with the picture of its dearest item.</summary>
    public IReadOnlyList<ItemGridEntry> Cards { get; private set; } = [];

    public string BarePath { get; private set; } = string.Empty;

    public string Heading { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (ListSort.Parse(Request.Query, Choices) is not { } sort)
        {
            return NotFound();
        }

        var read = await collectionListQuery.GetAsync(gameSlug, cancellationToken);
        if (read is not { Collections.Count: > 0 })
        {
            return NotFound();
        }

        Read = read;
        Sort = sort;
        Collections = sort.Current.Sort switch
        {
            "name" => read.Collections.OrderBy(collection => collection.Name, StringComparer.Ordinal).ToList(),
            "items" => read.Collections.OrderByDescending(collection => collection.ItemCount).ToList(),
            "value" => read.Collections.OrderByDescending(collection => collection.TotalValue).ToList(),
            _ => read.Collections,
        };
        BarePath = GameHubPaths.Collections(read.Game.Slug);
        Heading = text["Heading", read.Game.Name].Value;

        this.SetPageType(WebPageTypes.CollectionList);
        this.SetGame(read.Game.Slug, read.Game.Identifier);
        Metadata.CacheTags.Add(CacheTags.Catalogue(read.Game.Identifier));
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle", read.Game.ShortName].Value);
        Metadata.Description = text["Description", read.Game.Name].Value;
        Metadata.CanonicalPath = BarePath;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = read.Collections.Max(collection => collection.NewestPriceAtUtc);
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(read.Game.Name, GameHubPaths.Hub(read.Game.Slug)),
            new BreadcrumbEntry(text["BreadcrumbCollections"].Value, null),
        ];
        var entries = Collections.Select(collection => new ItemListEntry(collection.Name, CollectionPath(read.Game.Slug, collection.Slug))).ToList();
        foreach (var node in itemListNodeBuilder.Build(Metadata, Heading, entries.Count, entries))
        {
            Metadata.StructuredData.Add(node);
        }

        Stage = BuildStage(read);
        Cards = Collections.Select(collection => new ItemGridEntry(
            collection.Name,
            CollectionPath(read.Game.Slug, collection.Slug),
            collection.DearestItemImageSourceUrl ?? collection.ImageSourceUrl,
            collection.TotalValue,
            Note: BuildNote(collection))).ToList();
        Metadata.OpenGraph.Card = new PageShareCard(Heading, Cards.Select(card => new PageShareCardTile(card.ImageKey)));
        return Page();
    }

    public static string CollectionPath(string gameSlug, string collectionSlug) => GameHubPaths.Collections(gameSlug) + collectionSlug + "/";

    private StageContent BuildStage(CollectionListReadModel read)
    {
        var stage = new StageContent(
            Heading,
            Lead: text["Introduction"].Value,
            UpdatedAt: Metadata.ContentModifiedAtUtc is { } updated ? new DateTimeOffset(DateTime.SpecifyKind(updated, DateTimeKind.Utc)) : null,
            Trail: Metadata.Breadcrumb.Select(entry => new BreadcrumbItem(entry.Text, entry.Path)).ToList());
        var dearest = read.Collections.Where(collection => collection.TotalValue is not null).MaxBy(collection => collection.TotalValue);
        return dearest is null
            ? stage
            : stage with
            {
                ImageKey = dearest.DearestItemImageSourceUrl,
                Tint = pictureColour.GetHueStep(dearest.DearestItemImageSourceUrl),
                Number = formatter.FormatPrice(dearest.TotalValue),
                Note = text["StageNote", dearest.Name].Value,
                ActionText = text["StageAction"].Value,
                ActionUrl = CollectionPath(read.Game.Slug, dearest.Slug),
            };
    }

    private string BuildNote(CollectionListCollectionReadModel collection)
    {
        var items = collection.ItemCount == 1 ? text["OneItem"].Value : text["ManyItems", collection.ItemCount].Value;
        return collection.ReleasedOn is { } releasedOn ? text["NoteWithYear", items, releasedOn.Year].Value : items;
    }
}
