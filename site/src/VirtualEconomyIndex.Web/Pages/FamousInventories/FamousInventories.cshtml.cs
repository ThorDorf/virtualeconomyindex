using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary><c>/inventories/</c>: what known players own, what it is worth now, and whose items made or lost money today.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class FamousInventoriesModel(
    FamousInventoryBoard board,
    IPagePatternBuilder pagePatternBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<FamousInventoriesModel> text) : PublicPageModel
{
    public IStringLocalizer<FamousInventoriesModel> Text => text;

    public IReadOnlyList<FamousInventory> Inventories { get; private set; } = [];

    /// <summary>Who gained most and who lost most in 24 hours; without known changes the two most valuable.</summary>
    public IReadOnlyList<(string Label, FamousInventory Inventory, bool IsChange)> Leaders { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Inventories = await board.GetAsync(cancellationToken);
        var gained = Inventories.Where(inventory => inventory.DayChange > 0m).MaxBy(inventory => inventory.DayChange);
        var lost = Inventories.Where(inventory => inventory.DayChange < 0m).MinBy(inventory => inventory.DayChange);
        Leaders = gained is null && lost is null
            ? [.. Inventories.Take(2).Select((inventory, place) => (place == 0 ? "First" : "Second", inventory, false))]
            : [.. new[] { ("Lost", lost, true), ("Gained", gained, true) }.Where(leader => leader.Item2 is not null).Select(leader => (leader.Item1, leader.Item2!, leader.Item3))];

        this.SetPageType(WebPageTypes.ItemList);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription", Inventories.Count].Value;
        Metadata.CanonicalPath = FamousInventoriesPaths.Page;
        Metadata.IndexState = IndexState.Indexable;
        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Breadcrumb"].Value, null)];
        Metadata.OpenGraph.Card = new PageShareCard(text["Heading"].Value, Inventories.Select(inventory => formatter.Priced(inventory.Face.ImageKey, inventory.Value)));
    }
}
