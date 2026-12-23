using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.Kit;

/// <summary>"Build the kit" on the hub of a game that has slots in the configuration; left out while a slot has nothing to choose from.</summary>
public sealed class GameKitSection(
    IItemKindQuery itemKindQuery,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<GameKitSection> text,
    IOptions<GameKitOptions> options) : IPageSection<GameHubContext>
{
    private const int MinimumItemsPerSlot = 2;

    /// <summary>Right after the opening of the hub.</summary>
    public int Order => 100;

    public string PartialPath => "~/Pages/Games/Kit/_GameKit.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var gameSlug = context.Hub.Game.Slug;
        if (options.Value.Games.GetValueOrDefault(gameSlug) is not { Count: > 0 } slots)
        {
            return null;
        }

        var items = (await itemKindQuery.GetAsync(gameSlug, [.. slots.SelectMany(slot => slot.Kinds)], cancellationToken)).ToLookup(item => item.Kind, StringComparer.Ordinal);
        var choices = slots.Select(slot => (slot.Key, Items: Choose([.. slot.Kinds.SelectMany(kind => items[kind])]))).ToList();
        return choices.Any(slot => slot.Items.Count < MinimumItemsPerSlot)
            ? null
            : new GameKitModel(
                formatter.FormatPrice(choices.Sum(slot => slot.Items[0].Price)),
                [.. choices.Select(slot => new GameKitSlot(text["Slot." + slot.Key].Value, [.. slot.Items.Select(item => ToItem(item, gameSlug))]))]);
    }

    /// <summary>The cheapest of the slot, then items spread evenly up to the most expensive of those with much listed.</summary>
    private List<ItemKindReadModel> Choose(List<ItemKindReadModel> items)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var candidates = items
            .OrderByDescending(item => item.ListedValue)
            .Take(options.Value.CandidatesPerSlot)
            .Append(items.MinBy(item => item.Price)!)
            .OrderBy(item => item.Price)
            .DistinctBy(item => item.Price)
            .ToList();
        var count = Math.Min(candidates.Count, options.Value.ItemsPerSlot);
        return count < MinimumItemsPerSlot
            ? candidates
            : [.. Enumerable.Range(0, count).Select(position => candidates[position * (candidates.Count - 1) / (count - 1)])];
    }

    private GameKitItem ToItem(ItemKindReadModel item, string gameSlug) => new(
        item.Name,
        item.PagePath,
        item.ImageSourceUrl,
        formatter.FormatPrice(item.Price),
        item.Price.ToString(CultureInfo.InvariantCulture),
        ItemTintColour.AttributeValue(pictureColour.GetHueStep(item.ImageSourceUrl, gameSlug)));
}
