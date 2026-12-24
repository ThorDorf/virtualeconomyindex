using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceLists;

/// <summary>Links from an item of a game with price lists (task EXP-010) to every list, those the item is on first.</summary>
public sealed class PriceListsSection(
    IOptions<ItemPriceListOptions> options,
    IStringLocalizer<ItemPriceListModel> text,
    IStringLocalizer<PriceListsSection> sectionText) : IPageSection<ItemPageContext>
{
    public int Order => 1150;

    public string PartialPath => "~/Pages/Items/PriceLists/_PriceLists.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Item.Game.Slug;
        if (!options.Value.Games.TryGetValue(gameSlug, out var game) || game.Lists.Count < 2)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var links = game.Lists
            .OrderByDescending(list => list.Value.Contains(context.Item.Item.Name))
            .ThenBy(list => list.Value.SortOrder)
            .Select(list => new ChoiceItem(text.ForGame(list.Key + ".LinkText", gameSlug), ItemPriceListReader.PathOf(gameSlug, list.Key)))
            .ToList();
        return ValueTask.FromResult<object?>(new PriceListsSectionModel(sectionText["HeadingWithoutItems"].Value, text.ForGame("OtherListsHeading", gameSlug), links));
    }
}
