using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Works out what the highest level costs with each training method of a list, materials included.</summary>
public sealed class ItemPriceListMethodComparisonBuilder(
    IDisplayFormatter formatter,
    IStringLocalizer<ItemPriceListModel> text,
    IOptions<ItemPriceListOptions> options)
{
    private const string NameColumn = "name";

    /// <summary>
    /// The comparison, or null when the list compares no methods or none of them has prices. <paramref name="methodPrices"/> holds
    /// the prices of the items and materials the list itself does not show.
    /// </summary>
    public ItemPriceListMethodComparison? Build(string gameSlug, string listSlug, ItemPriceListReadModel list, ItemPriceListReadModel? methodPrices)
    {
        ArgumentNullException.ThrowIfNull(list);

        var game = options.Value.Games[gameSlug];
        var definition = game.Lists[listSlug];
        var prices = PricesByName(list, methodPrices);
        var methods = definition.Methods
            .OrderBy(method => method.Value.SortOrder)
            .Select(method => new PricedMethod(method.Key, method.Value, PriceItems(definition, method.Value, prices, game.ExperienceForHighestLevel)))
            .Where(method => method.Items.Count > 0)
            .ToList();
        if (methods.Count == 0)
        {
            return null;
        }

        var shared = methods.Where(method => IsShared(definition, method.Method)).ToList();
        var tables = new List<ItemPriceListMethodTable>();
        if (shared.Count > 0)
        {
            tables.Add(BuildSharedTable(listSlug, shared));
        }

        tables.AddRange(methods.Except(shared).Select(method => BuildOwnTable(listSlug, method)));
        return new ItemPriceListMethodComparison(
            BuildBars(listSlug, methods),
            text["MethodsNote", options.Value.MaximumDaysToBuyMethodItems].Value,
            tables,
            BuildExample(listSlug, definition, shared),
            [.. methods.Select(method => new ItemPriceListMethodExplanation(
                MethodText(listSlug, method.Key),
                MethodText(listSlug, method.Key + ".Text"),
                method.Method.SourceUrl))],
            BuildLead(listSlug, methods));
    }

    /// <summary>One method with one item, or null when either is unknown or has no price. The item is named by the last part of its address.</summary>
    public ItemPriceListMethodCost? FindCost(
        string gameSlug,
        string listSlug,
        ItemPriceListReadModel list,
        ItemPriceListReadModel? methodPrices,
        string methodKey,
        string itemSlug,
        int? level)
    {
        ArgumentNullException.ThrowIfNull(list);

        var game = options.Value.Games[gameSlug];
        var definition = game.Lists[listSlug];
        if (!definition.Methods.TryGetValue(methodKey, out var method))
        {
            return null;
        }

        var experience = level is { } wanted ? RuneScapeExperience.ForLevel(wanted) : game.ExperienceForHighestLevel;
        var item = PriceItems(definition, method, PricesByName(list, methodPrices), experience)
            .Find(item => string.Equals(item.Row.Name.Replace(' ', '-'), itemSlug, StringComparison.OrdinalIgnoreCase));
        return item is null
            ? null
            : new ItemPriceListMethodCost(
                MethodText(listSlug, methodKey),
                item.Row,
                level ?? RuneScapeExperience.HighestLevel,
                item.Units,
                item.Cost,
                method.UnitsPerHour > 0 ? item.Units / method.UnitsPerHour : null);
    }

    private static Dictionary<string, ItemPriceListRowReadModel> PricesByName(ItemPriceListReadModel list, ItemPriceListReadModel? methodPrices)
    {
        var prices = new Dictionary<string, ItemPriceListRowReadModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in list.Rows.Concat(methodPrices?.Rows ?? []))
        {
            prices.TryAdd(row.Name, row);
        }

        return prices;
    }

    /// <summary>The method of the first bar. Its line is the cost of the items, so a method that needs materials as well has none.</summary>
    private ItemPriceListMethodLead BuildLead(string listSlug, List<PricedMethod> methods)
    {
        var (key, lead) = methods.Select(method => (method.Key, Lead: FindLead(method))).MinBy(method => method.Lead.Cost);
        return new ItemPriceListMethodLead(
            text["MethodWithItem", MethodText(listSlug, key), lead.Row.Name].Value,
            lead.Group.RequiredLevel,
            lead.Cost,
            SellsProduct: false,
            lead.Row,
            lead.Group.Materials.Count > 0 ? [] : [.. lead.Row.Closes.Select(close => new ChartPoint(close.Date, close.Price * lead.Units))]);
    }

    /// <summary>The items of a method that have a price for themselves and for all their materials, the cheapest first.</summary>
    private static List<PricedItem> PriceItems(
        ItemPriceListDefinition definition,
        ItemPriceListMethod method,
        Dictionary<string, ItemPriceListRowReadModel> prices,
        int experienceForHighestLevel)
    {
        var groups = method.Groups.Count > 0 ? method.Groups : [GroupOfList(definition, method)];
        var items = new List<PricedItem>();
        foreach (var group in groups.Where(group => group.Materials.All(material => prices.ContainsKey(material.Name))))
        {
            var materialSetPrice = group.Materials.Sum(material => material.Quantity * prices[material.Name].Price);
            foreach (var item in group.Items.Where(item => item.Experience is > 0m && prices.ContainsKey(item.Name)))
            {
                var baseExperience = item.Experience!.Value;
                var units = Math.Ceiling(experienceForHighestLevel / (baseExperience * group.ExperienceMultiplier));
                var materialSets = group.ExperiencePerMaterialSet is { } covered ? Math.Ceiling(units * baseExperience / covered) : units;
                var row = prices[item.Name];
                items.Add(new PricedItem(row, group, units, (units * row.Price) + (materialSets * materialSetPrice)));
            }
        }

        return [.. items.OrderBy(item => item.Cost)];
    }

    private static ItemPriceListMethodGroup GroupOfList(ItemPriceListDefinition definition, ItemPriceListMethod method)
    {
        var group = new ItemPriceListMethodGroup { ExperienceMultiplier = method.ExperienceMultiplier };
        foreach (var item in definition.Items)
        {
            group.Items.Add(item);
        }

        return group;
    }

    private List<ItemPriceListMethodBar> BuildBars(string listSlug, List<PricedMethod> methods)
    {
        var leads = methods.Select(method => (method.Key, Lead: FindLead(method))).OrderBy(method => method.Lead.Cost).ToList();
        return [.. leads.Select(method => new ItemPriceListMethodBar(
            MethodText(listSlug, method.Key),
            formatter.FormatCompactPrice(method.Lead.Cost),
            UnitsNote(listSlug, method.Key, method.Lead),
            (int)Math.Round(method.Lead.Cost / leads[^1].Lead.Cost * 100m))
        {
            Cost = method.Lead.Cost,
            Units = method.Lead.Units,
        })];
    }

    /// <summary>What to buy, with a warning when it is hardly traded and the danger of the method when it has one.</summary>
    private string UnitsNote(string listSlug, string methodKey, PricedItem lead)
    {
        var units = text["MethodUnits", FormatCount(lead.Units), lead.Row.Name].Value;
        var danger = text[listSlug + ".Method." + methodKey + ".Danger"];
        var warnings = new List<string>();
        if (!options.Value.IsTradedEnough(lead.Row.DailyVolume, lead.Units))
        {
            warnings.Add(text["MethodHardlyTraded", options.Value.MaximumDaysToBuyMethodItems].Value);
        }

        if (!danger.ResourceNotFound)
        {
            warnings.Add(danger.Value);
        }

        return string.Join(". ", [units, .. warnings]);
    }

    /// <summary>The cheapest item that is traded enough to be bought in time; the cheapest of all while no trades are known.</summary>
    private PricedItem FindLead(PricedMethod method) =>
        method.Items.FirstOrDefault(item => options.Value.IsTradedEnough(item.Row.DailyVolume, item.Units)) ?? method.Items[0];

    private ItemPriceListMethodTable BuildSharedTable(string listSlug, List<PricedMethod> methods)
    {
        var columns = new List<ColumnDefinition> { new(NameColumn, text["ColumnItem"].Value) };
        columns.AddRange(methods.Select(method => new ColumnDefinition(method.Key, MethodText(listSlug, method.Key + ".Column"), Numeric: true)));
        var rows = methods
            .SelectMany(method => method.Items.Select(item => (method.Key, Item: item)))
            .GroupBy(entry => entry.Item.Row.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(entries => entries.Min(entry => entry.Item.Cost))
            .Select(entries =>
            {
                var cells = methods.ToDictionary(method => method.Key, _ => formatter.MissingValueHtml());
                cells[NameColumn] = Name(entries.First().Item.Row);
                foreach (var (key, item) in entries)
                {
                    // Without the unit, which the heading of the table names, so that all methods fit on a phone.
                    cells[key] = Encoded(FormatCount(item.Cost));
                }

                return new DataTableRow(cells);
            });
        return new ItemPriceListMethodTable(text[listSlug + ".MethodsTableHeading"].Value, text[listSlug + ".MethodsTableText"].Value, columns, [.. rows]);
    }

    private ItemPriceListMethodTable BuildOwnTable(string listSlug, PricedMethod method) => new(
        MethodText(listSlug, method.Key + ".TableHeading"),
        MethodText(listSlug, method.Key + ".TableText"),
        [
            new(NameColumn, text["ColumnItem"].Value),
            new("highestLevel", text["ColumnHighestLevel"].Value, Numeric: true),
            new("price", text["ColumnPrice"].Value, Numeric: true, Priority: 3),
            new("materials", text[listSlug + ".ColumnMaterials"].Value, Numeric: true, Priority: 3),
            new("units", text["ColumnUnits"].Value, Numeric: true, Priority: 2),
            new("volume", text["ColumnDailyVolume"].Value, Numeric: true),
            new("level", text[listSlug + ".ColumnRequiredLevel"].Value, Numeric: true, Priority: 2),
        ],
        [.. method.Items.Select(item => new DataTableRow(new Dictionary<string, IHtmlContent>
        {
            [NameColumn] = Name(item.Row),
            ["highestLevel"] = Encoded(formatter.FormatCompactPrice(item.Cost)),
            ["price"] = Encoded(formatter.FormatCompactPrice(item.Row.Price)),
            ["materials"] = Encoded(formatter.FormatCompactPrice((item.Cost / item.Units) - item.Row.Price)),
            ["units"] = Encoded(FormatCount(item.Units)),
            ["volume"] = item.Row.DailyVolume is { } volume ? Encoded(FormatCount(volume)) : formatter.MissingValueHtml(),
            ["level"] = item.Group.RequiredLevel is { } level ? Encoded(level.ToString(CultureInfo.InvariantCulture)) : formatter.MissingValueHtml(),
        }))]);

    /// <summary>The cost of the example item with every method of the shared table, and what the first costs more than the last.</summary>
    private string? BuildExample(string listSlug, ItemPriceListDefinition definition, List<PricedMethod> methods)
    {
        var costs = methods
            .Select(method => method.Items.FirstOrDefault(item => string.Equals(item.Row.Name, definition.MethodExampleItem, StringComparison.OrdinalIgnoreCase))?.Cost)
            .OfType<decimal>()
            .ToList();
        return costs.Count == 0 || costs.Count < definition.Methods.Values.Count(method => IsShared(definition, method))
            ? null
            : text[
                listSlug + ".MethodsExample",
                [definition.MethodExampleItem!, .. costs.Select(cost => formatter.FormatCompactPrice(cost)), formatter.FormatCompactPrice(costs[0] - costs[^1])]].Value;
    }

    /// <summary>True for a method that uses the items of the list, so that it is a column of the shared table.</summary>
    private static bool IsShared(ItemPriceListDefinition definition, ItemPriceListMethod method) =>
        method.Groups.Count == 0
        || method.Groups.Any(group => group.Items.Any(item => string.Equals(item.Name, definition.MethodExampleItem, StringComparison.OrdinalIgnoreCase)));

    private string MethodText(string listSlug, string key) => text[listSlug + ".Method." + key].Value;

    private string FormatCount(decimal count) => formatter.FormatCount((long)Math.Round(count, MidpointRounding.AwayFromZero), CountContext.Table);

    private static IHtmlContent Name(ItemPriceListRowReadModel row)
    {
        if (row.UrlPath is null)
        {
            return Encoded(row.Name);
        }

        var link = new TagBuilder("a");
        link.Attributes["href"] = row.UrlPath;
        link.InnerHtml.Append(row.Name);
        return link;
    }

    private static HtmlString Encoded(string value) => new(WebUtility.HtmlEncode(value));

    /// <param name="Row">The item and its price.</param>
    /// <param name="Group">The group of the method the item is in.</param>
    /// <param name="Units">How many of the item the highest level takes.</param>
    /// <param name="Cost">What those and their materials cost.</param>
    private sealed record PricedItem(ItemPriceListRowReadModel Row, ItemPriceListMethodGroup Group, decimal Units, decimal Cost);

    private sealed record PricedMethod(string Key, ItemPriceListMethod Method, List<PricedItem> Items);
}
