using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary><c>{{table:skill-costs}}</c>: the cheapest way to the highest level of every skill with a price list, the most expensive skill first.</summary>
public sealed class SkillCostsTableSource(
    ItemPriceListMethodComparer comparer,
    IOptions<ItemPriceListOptions> listOptions,
    IStringLocalizer<ItemPriceListModel> listText,
    TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "skill-costs";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        var gameSlug = table.GameSlug(context);
        if (arguments.Count != 0 || !listOptions.Value.Games.TryGetValue(gameSlug, out var game))
        {
            return null;
        }

        var skills = new List<(string ListSlug, ItemPriceListMethodBar Cheapest)>();
        foreach (var listSlug in game.Lists.Where(list => list.Value.Methods.Count > 0).Select(list => list.Key))
        {
            if (await comparer.CompareAsync(gameSlug, listSlug, cancellationToken) is { Bars: [var cheapest, ..] })
            {
                skills.Add((listSlug, cheapest));
            }
        }

        return skills.Count == 0
            ? null
            : new TableBlockViewModel(
                table.Text("SkillCostsCaption"),
                [
                    table.TextColumn("Skill"),
                    table.NumberColumn("CostOfHighestLevel"),
                    table.TextColumn("CheapestMethod"),
                    table.TextColumn("WhatItTakes", priority: 2),
                ],
                [.. skills.OrderByDescending(skill => skill.Cheapest.Cost).Select(skill => TableBlockFactory.Row(
                    stale: false,
                    ("Skill", table.Link(listText[skill.ListSlug + ".Choice"].Value, ItemPriceListReader.PathOf(gameSlug, skill.ListSlug))),
                    ("CostOfHighestLevel", table.Plain(skill.Cheapest.CostText)),
                    ("CheapestMethod", table.Plain(skill.Cheapest.Name)),
                    ("WhatItTakes", table.Plain(skill.Cheapest.Note))))],
                table.Text("SkillCostsSource"));
    }
}
