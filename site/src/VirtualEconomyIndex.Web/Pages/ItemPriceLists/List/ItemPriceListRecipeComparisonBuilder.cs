using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>
/// Works out what the highest level costs with each recipe of a list: the materials, less what the products sell for after the
/// tax of the exchange. A recipe can cost less than nothing.
/// </summary>
public sealed class ItemPriceListRecipeComparisonBuilder(
    IDisplayFormatter formatter,
    IStringLocalizer<ItemPriceListModel> text,
    IOptions<ItemPriceListOptions> options)
{
    private const decimal Thousand = 1_000m;
    private const string ThousandSuffix = "K";
    private const decimal Million = 1_000_000m;
    private const string MillionSuffix = "M";

    /// <summary>
    /// The comparison, or null when the list has no recipes or none of them has prices. <paramref name="methodPrices"/> holds the
    /// prices of everything the recipes use.
    /// </summary>
    public ItemPriceListMethodComparison? Build(string gameSlug, string listSlug, ItemPriceListReadModel? methodPrices)
    {
        var game = options.Value.Games[gameSlug];
        var definition = game.Lists[listSlug];
        var prices = (methodPrices?.Rows ?? []).ToDictionary(row => row.Name, StringComparer.OrdinalIgnoreCase);
        var methods = definition.Methods.Where(method => method.Value.Recipes.Count > 0).OrderBy(method => method.Value.SortOrder).ToList();
        var recipes = methods
            .SelectMany(method => method.Value.Recipes)
            .Where(recipe => recipe.Parts.All(part => prices.ContainsKey(part.Name)))
            .Select(recipe => Price(game, recipe, prices, methodPrices!.LastDate))
            .OrderBy(recipe => recipe.Cost)
            .ToList();
        if (recipes.Count == 0)
        {
            return null;
        }

        var traded = recipes.Where(IsTradedEnough).ToList();
        var shown = (traded.Count > 0 ? traded : recipes).Where(recipe => recipe.Recipe.RequiredLevel < ItemPriceListGameOptions.HighestLevel).Take(options.Value.MaximumRecipeBars).ToList();
        var lead = (traded.Count > 0 ? traded : recipes).Find(recipe => recipe.Recipe.RequiredLevel <= options.Value.MaximumLeadLevel) ?? recipes[0];
        var experience = game.ExperienceForHighestLevel.ToString("N0", CultureInfo.InvariantCulture);
        return new ItemPriceListMethodComparison(
            BuildBars(shown),
            text["RecipesNote", options.Value.MaximumDaysToBuyMethodItems, options.Value.RecipeAverageDays, experience].Value
                + (recipes.Exists(recipe => recipe.Recipe.Product is not null) ? " " + text["RecipesNoteSale"].Value : string.Empty),
            [BuildTable(gameSlug, listSlug, recipes)],
            null,
            [.. methods.Select(method => new ItemPriceListMethodExplanation(
                text.ForGame(listSlug + ".Method." + method.Key, gameSlug),
                text.ForGame(listSlug + ".Method." + method.Key + ".Text", gameSlug),
                method.Value.SourceUrl))],
            new ItemPriceListMethodLead(lead.Recipe.Title, lead.Recipe.RequiredLevel, lead.Cost, lead.Recipe.Product is not null, lead.Shown, BuildPoints(game, lead.Recipe, prices, methodPrices!.LastDate)));
    }

    /// <summary>Puts the cheapest method or recipe on the stage of the list: what the highest level costs with it, and that cost over the past year.</summary>
    public StageContent WithLead(StageContent stage, ItemPriceListMethodLead lead)
    {
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(lead);

        // A small cost keeps its digits: 707.6K and not 0.7M.
        var (size, suffix) = Math.Abs(lead.Cost) < Million ? (Thousand, ThousandSuffix) : (Million, MillionSuffix);

        // A recipe that earns gold shows the profit, so that a rising line is good news.
        var sign = lead.Cost < 0m ? -1m : 1m;
        var points = lead.Points.Select(point => new ChartPoint(point.Date, point.Value * sign / size)).ToList();
        var canChange = !lead.SellsProduct && points.Count > 1 && points[0].Value > 0m && points[^1].Value > 0m;
        return stage with
        {
            ImageKey = lead.Item.ImageSourceUrl,
            Number = (lead.Cost * sign / size).ToString("N1", CultureInfo.InvariantCulture) + suffix,
            Unit = text[lead.Cost < 0m ? "UnitEarned" : "UnitToHighestLevel"].Value,
            ChangePercent = canChange ? ((points[^1].Value / points[0].Value) - 1m) * 100m : null,
            HasMeaningfulChange = canChange,
            Note = lead.RequiredLevel is { } level and > 1 ? text["StageNoteRecipe", lead.Title, level].Value : lead.Title,
            Points = points,
            PointFormat = new StageNumberFormat(Decimals: 1, Suffix: suffix),
        };
    }

    private PricedRecipe Price(ItemPriceListGameOptions game, ItemPriceListRecipe recipe, Dictionary<string, ItemPriceListRowReadModel> prices, DateOnly lastDate)
    {
        var units = Math.Ceiling(game.ExperienceForHighestLevel / recipe.Experience);
        var (spent, received) = OneUnit(game, recipe, name => PriceOn(prices[name], lastDate));

        // The scarcest part decides how often the recipe can be made in a day.
        var volumes = recipe.Parts.Select(part => prices[part.Name].DailyVolume / part.Quantity).ToList();
        return new PricedRecipe(recipe, prices[(recipe.Product ?? recipe.Materials[0]).Name], units, units * (spent - received), units * spent, volumes.Contains(null) ? null : volumes.Min());
    }

    /// <summary>The gold one unit takes, and what its product sells for after the tax.</summary>
    private static (decimal Spent, decimal Received) OneUnit(ItemPriceListGameOptions game, ItemPriceListRecipe recipe, Func<string, decimal> priceOf) =>
        (recipe.Coins + recipe.Materials.Sum(material => material.Quantity * priceOf(material.Name)),
            recipe.Product is { } product ? product.Quantity * game.AfterSaleTax(priceOf(product.Name)) : 0m);

    /// <summary>
    /// The average close of the days up to <paramref name="date"/>. A recipe lives on the small difference
    /// between two large prices, so the noise of a single day would decide the order. Null without a close in those days.
    /// </summary>
    private decimal? AveragePrice(IReadOnlyList<ItemPriceListCloseReadModel> closes, DateOnly date)
    {
        var first = date.AddDays(1 - options.Value.RecipeAverageDays);
        var averaged = closes.Where(close => close.Date >= first && close.Date <= date).Select(close => close.Price).ToList();
        return averaged.Count == 0 ? null : averaged.Average();
    }

    /// <summary>The price on the last day, also of an item whose history is shorter than the change window; the latest close when it has none in the days averaged.</summary>
    private decimal PriceOn(ItemPriceListRowReadModel row, DateOnly lastDate) => AveragePrice(row.Closes.Count > 0 ? row.Closes : row.RecentCloses, lastDate) ?? row.Price;

    /// <summary>The cost of the highest level on every day all parts have a price; it ends with the cost on the page.</summary>
    private List<ChartPoint> BuildPoints(ItemPriceListGameOptions game, ItemPriceListRecipe recipe, Dictionary<string, ItemPriceListRowReadModel> prices, DateOnly lastDate)
    {
        var units = Math.Ceiling(game.ExperienceForHighestLevel / recipe.Experience);
        var points = new List<ChartPoint>();
        foreach (var date in prices[recipe.Materials[0].Name].Closes.Select(close => close.Date).Where(date => date < lastDate).Append(lastDate))
        {
            var onDate = recipe.Parts.ToDictionary(
                part => part.Name,
                part => date == lastDate && prices[part.Name].Closes.Count > 0 ? PriceOn(prices[part.Name], date) : AveragePrice(prices[part.Name].Closes, date),
                StringComparer.OrdinalIgnoreCase);
            if (!onDate.ContainsValue(null))
            {
                var (spent, received) = OneUnit(game, recipe, name => onDate[name]!.Value);
                points.Add(new ChartPoint(date, units * (spent - received)));
            }
        }

        return points;
    }

    private bool IsTradedEnough(PricedRecipe recipe) => options.Value.IsTradedEnough(recipe.DailyUnits, recipe.Units);

    private List<ItemPriceListMethodBar> BuildBars(List<PricedRecipe> recipes)
    {
        var highest = recipes[^1].Cost;
        return [.. recipes.Select(recipe => new ItemPriceListMethodBar(
            recipe.Recipe.Title,
            CostText(recipe.Cost),
            BarNote(recipe),
            highest <= 0m ? 0 : (int)Math.Round(Math.Max(0m, recipe.Cost) / highest * 100m))
        {
            Cost = recipe.Cost,
            Units = recipe.Recipe.Product is null ? recipe.Units * recipe.Recipe.Materials[0].Quantity : recipe.Units,
            RequiredLevel = recipe.Recipe.RequiredLevel,
        })];
    }

    private string BarNote(PricedRecipe recipe)
    {
        // What is made is counted when it is sold, and otherwise what is bought.
        var material = recipe.Recipe.Materials[0];
        var note = recipe.Recipe.Product is null
            ? text["RecipeMaterials", FormatCount(recipe.Units * material.Quantity), material.Name, recipe.Recipe.RequiredLevel].Value
            : text["RecipeUnits", FormatCount(recipe.Units), recipe.Recipe.RequiredLevel].Value;
        return IsTradedEnough(recipe) ? note : note + ". " + text["MethodHardlyTraded", options.Value.MaximumDaysToBuyMethodItems].Value;
    }

    private ItemPriceListMethodTable BuildTable(string gameSlug, string listSlug, List<PricedRecipe> recipes)
    {
        var sells = recipes.Exists(recipe => recipe.Recipe.Product is not null);
        var columns = new List<ColumnDefinition>
        {
            new("name", text["ColumnRecipe"].Value),
            new("highestLevel", text["ColumnHighestLevel"].Value, Numeric: true),
            new("perExperience", text["ColumnPerExperience"].Value, Numeric: true),
            new("experience", text["ColumnExperience"].Value, Numeric: true, Priority: 3),
            new("units", text["ColumnUnits"].Value, Numeric: true, Priority: 2),
            new("level", text["ColumnRequiredLevel"].Value, Numeric: true, Priority: 2),
        };
        if (sells)
        {
            columns.Insert(2, new("spent", text["ColumnSpent"].Value, Numeric: true, Priority: 2));
        }

        return new ItemPriceListMethodTable(
            text.ForGame(listSlug + ".MethodsTableHeading", gameSlug),
            text.ForGame(listSlug + ".MethodsTableText", gameSlug),
            columns,
            [.. recipes.Select(recipe => new DataTableRow(new Dictionary<string, IHtmlContent>
            {
                ["name"] = Name(recipe),
                ["highestLevel"] = Encoded(CostText(recipe.Cost)),
                ["spent"] = Encoded(formatter.FormatCompactPrice(recipe.Spent)),
                ["perExperience"] = Encoded(PerExperienceText(recipe.Cost / recipe.Units / recipe.Recipe.Experience)),
                ["experience"] = Encoded(recipe.Recipe.Experience.ToString("0.##", CultureInfo.InvariantCulture)),
                ["units"] = Encoded(FormatCount(recipe.Units)),
                ["level"] = Encoded(recipe.Recipe.RequiredLevel.ToString(CultureInfo.InvariantCulture)),
            }))]);
    }

    private string CostText(decimal cost) => cost < 0m
        ? text["CostEarned", formatter.FormatCompactPrice(-cost)].Value
        : formatter.FormatCompactPrice(cost);

    private string PerExperienceText(decimal cost)
    {
        var amount = text["AmountPerExperience", Math.Abs(cost).ToString("N1", CultureInfo.InvariantCulture)].Value;
        return cost < 0m ? text["CostEarned", amount].Value : amount;
    }

    private string FormatCount(decimal count) => formatter.FormatCount((long)Math.Round(count, MidpointRounding.AwayFromZero), CountContext.Table);

    private IHtmlContent Name(PricedRecipe recipe)
    {
        var title = IsTradedEnough(recipe) ? recipe.Recipe.Title : text["RecipeHardlyTraded", recipe.Recipe.Title].Value;
        if (recipe.Shown.UrlPath is null)
        {
            return Encoded(title);
        }

        var link = new TagBuilder("a");
        link.Attributes["href"] = recipe.Shown.UrlPath;
        link.InnerHtml.Append(title);
        return link;
    }

    private static HtmlString Encoded(string value) => new(WebUtility.HtmlEncode(value));

    /// <param name="Recipe">The recipe.</param>
    /// <param name="Shown">The item its name leads to: the product, or the first material when nothing is sold.</param>
    /// <param name="Units">How often it is made for the highest level.</param>
    /// <param name="Cost">What that costs after the products are sold.</param>
    /// <param name="Spent">What the materials cost before anything is sold.</param>
    /// <param name="DailyUnits">How often a day the trades of all parts would allow it; null when the trades of one are not known.</param>
    private sealed record PricedRecipe(ItemPriceListRecipe Recipe, ItemPriceListRowReadModel Shown, decimal Units, decimal Cost, decimal Spent, decimal? DailyUnits);
}
