using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>
/// The link modules of a list (playbook section 6.2, row List): the parent list, the game hub and the list of all items,
/// and the game's tools. Sibling lists are not linked because <c>ItemListReadModel</c> does not name them.
/// </summary>
public sealed class ItemListLinks(
    ILinkModuleBuilder builder,
    IPageIndexStateResolver indexStates,
    ToolCatalogue toolCatalogue,
    IStringLocalizerFactory localizerFactory,
    IStringLocalizer<ItemListText> text,
    IDisplayFormatter formatter,
    IAllItemsPageQuery allItemsPageQuery)
{
    public async Task<LinkModule?> BuildRelatedGroupsAsync(ItemListReadModel list, string currentPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(list);

        var candidates = new List<LinkCandidate>();
        var textSuffix = formatter.PricesAreConvertible ? string.Empty : ItemListText.InGameCurrencySuffix;
        var gamePath = "/" + list.Game.Slug + "/";
        foreach (var entry in list.Breadcrumb.SkipLast(1).Reverse())
        {
            if (entry.Path is null)
            {
                continue;
            }

            var labelKey = (entry.Path == gamePath ? "LinkGameHub" : "LinkCategory") + textSuffix;
            var categoryPath = entry.Path.Trim('/');
            var label = text.ForGame(
                labelKey,
                list.Game.ShortName,
                entry.Name,
                ItemListNames.For(text, categoryPath[(categoryPath.IndexOf('/', StringComparison.Ordinal) + 1)..], entry.Name).SentenceStart);
            candidates.Add(new LinkCandidate(label, entry.Path, entry.Path == gamePath ? IndexState.Indexable : await indexStates.ResolveAsync(entry.Path, cancellationToken)));
        }

        // The hub and the all-items page are not gated, but the latter is empty until the first item page is released.
        if ((await allItemsPageQuery.GetAsync(list.Game.Slug, 1, cancellationToken))?.TotalCount > 0)
        {
            candidates.Add(new LinkCandidate(text.ForGame("LinkAllItems", list.Game.ShortName, list.Game.ShortName), gamePath + "all-items/", IndexState.Indexable));
        }

        return builder.Build(WebPageTypes.ItemList, "RelatedGroups", currentPath, candidates);
    }

    public LinkModule? BuildTools(string gameSlug, string currentPath)
    {
        var candidates = toolCatalogue.GetTools(gameSlug).Select(tool => new LinkCandidate(
            localizerFactory.Create(tool.ResourceType)[tool.TitleResourceKey].Value,
            "/" + gameSlug + "/tools/" + tool.ToolSlug + "/",
            IndexState.Indexable));

        // The maximum of the module is the configured "List:Tools".
        return builder.Build("List", "Tools", currentPath, candidates);
    }
}
