using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Turns a price list into its stage, figures, chart and table. A training list is ordered by the cost of one point of experience.</summary>
public sealed class ItemPriceListViewBuilder(
    IDisplayFormatter formatter,
    IStringLocalizer<ItemPriceListModel> text,
    IItemPictureColour pictureColour,
    IOptions<ItemPriceListOptions> options)
{
    private const decimal ChartStart = 100m;

    public ItemPriceListView Build(string gameSlug, string listSlug, ItemPriceListReadModel list)
    {
        ArgumentNullException.ThrowIfNull(list);

        var game = options.Value.Games[gameSlug];
        var definition = game.Lists[listSlug];
        var rows = OrderRows(definition, list);
        var isTraining = IsTraining(definition);
        var windowDays = game.ChangeWindowDaysOf(listSlug);
        var lead = FindLead(definition, rows, game.ExperienceForHighestLevel);
        return new ItemPriceListView(
            BuildStage(gameSlug, listSlug, list, rows, lead) with
            {
                Lead = text.ForGame(listSlug + ".Introduction", gameSlug) is var introduction && introduction != listSlug + ".Introduction" ? introduction : null,
                ActionText = lead?.Row.UrlPath is null ? null : text["StageItemLink", lead.Row.Name].Value,
                ActionUrl = lead?.Row.UrlPath,
                Choices = [.. game.Lists
                    .OrderBy(choice => choice.Value.SortOrder)
                    .Select(choice => new ChoiceItem(text.ForGame(choice.Key + ".Choice", gameSlug), ItemPriceListReader.PathOf(gameSlug, choice.Key), choice.Key == listSlug))],
                ChoicesLabel = text["ChoicesLabel"].Value,
            },
            BuildTiles(gameSlug, windowDays, rows, lead, isTraining),
            BuildChart(gameSlug, windowDays, list.Rows),
            BuildColumns(gameSlug, windowDays, isTraining, definition.IsRankedByValue),
            [.. rows.Select(entry => BuildRow(entry.Row, entry.Experience, game.ExperienceForHighestLevel))]);
    }

    /// <summary>The stage of another list at the end of the page: its leading item, and the way there.</summary>
    public StageContent BuildNextStage(string gameSlug, string listSlug, ItemPriceListReadModel list)
    {
        ArgumentNullException.ThrowIfNull(list);

        var game = options.Value.Games[gameSlug];
        var definition = game.Lists[listSlug];
        var rows = OrderRows(definition, list);
        return BuildStage(gameSlug, listSlug, list, rows, FindLead(definition, rows, game.ExperienceForHighestLevel)) with
        {
            Kind = null,
            ActionText = text.ForGame(listSlug + ".Action", gameSlug),
            ActionUrl = ItemPriceListReader.PathOf(gameSlug, listSlug),
        };
    }

    /// <summary>The item the stage of the list is about, or null without prices.</summary>
    public string? FindLeadName(string gameSlug, string listSlug, ItemPriceListReadModel list) => FindLead(gameSlug, listSlug, list)?.Row.Name;

    /// <summary>What the highest level costs with that item, or null for a list that is not about training.</summary>
    public (decimal Cost, string ItemName)? FindCheapestHighestLevel(string gameSlug, string listSlug, ItemPriceListReadModel list) =>
        FindLead(gameSlug, listSlug, list) is { Experience: > 0m } lead
            ? (CostOfHighestLevel(lead, options.Value.Games[gameSlug].ExperienceForHighestLevel), lead.Row.Name)
            : null;

    private PricedRow? FindLead(string gameSlug, string listSlug, ItemPriceListReadModel list)
    {
        ArgumentNullException.ThrowIfNull(list);
        var game = options.Value.Games[gameSlug];
        return FindLead(game.Lists[listSlug], OrderRows(game.Lists[listSlug], list), game.ExperienceForHighestLevel);
    }

    private static bool IsTraining(ItemPriceListDefinition definition) => definition.Items.Any(item => item.Experience is > 0m);

    /// <summary>The rows with the experience of one item; a training list starts with the cheapest experience.</summary>
    private static List<PricedRow> OrderRows(ItemPriceListDefinition definition, ItemPriceListReadModel list)
    {
        if (!IsTraining(definition))
        {
            return [.. list.Rows.Select(row => new PricedRow(row, 0m))];
        }

        // An item without an experience value has no place in a training list.
        var experiences = definition.Items
            .Where(item => item.Experience is > 0m)
            .ToDictionary(item => item.Name, item => item.Experience!.Value * definition.ExperienceMultiplier, StringComparer.OrdinalIgnoreCase);
        return [.. list.Rows
            .Where(row => experiences.ContainsKey(row.Name))
            .Select(row => new PricedRow(row, experiences[row.Name]))
            .OrderBy(entry => entry.Row.Price / entry.Experience)];
    }

    /// <summary>The first item of a ranking, or the cheapest of a training list that is traded enough; elsewhere the item that moved the most over the change window among those
    /// in the chart, because a rarely traded or very cheap item can double without meaning.</summary>
    private PricedRow? FindLead(ItemPriceListDefinition definition, List<PricedRow> rows, int experienceForHighestLevel) =>
        IsTraining(definition) ? rows.FirstOrDefault(entry => options.Value.IsTradedEnough(entry.Row.DailyVolume, Math.Ceiling(experienceForHighestLevel / entry.Experience))) ?? rows.FirstOrDefault()
            : definition.IsRankedByValue ? rows.FirstOrDefault()
            : rows.Where(entry => entry.Row.Closes.Count >= SvgChartRenderer.MinimumPoints).Take(options.Value.ChartItemCount).MaxBy(entry => Math.Abs(entry.Row.ChangeWindowPercent ?? 0m)) ?? rows.FirstOrDefault();

    private StageContent BuildStage(string gameSlug, string listSlug, ItemPriceListReadModel list, List<PricedRow> rows, PricedRow? lead)
    {
        var game = options.Value.Games[gameSlug];
        var stage = new StageContent(text.ForGame(listSlug + ".LinkText", gameSlug), list.GameName, Tint: game.Lists[listSlug].Tint ?? game.Tint) { HasSmallKind = true };
        if (lead is null)
        {
            return stage;
        }

        // The large number and the line are the same figure: the price, or the price of one point of experience.
        var isTraining = lead.Experience > 0m;
        var divisor = isTraining ? lead.Experience : 1m;
        var scale = StageNumberScale.For(lead.Row.Price / divisor);
        var noteKey = isTraining ? listSlug + ".StageNote" : game.Lists[listSlug].IsRankedByValue ? "StageNoteMostTraded" : "StageNoteMove";
        var pageFormat = formatter.PageNumberFormat;

        // Gold is written out beside the number; every other currency is printed as on the item pages.
        var isGold = isTraining || pageFormat.Suffix.Trim() == text["UnitGold"].Value;
        var image = game.Lists[listSlug].IsRankedByValue ? lead.Row.ImageSourceUrl : null;
        return stage with
        {
            ImageKey = image,
            Tint = image is null ? stage.Tint : pictureColour.GetHueStep(image, gameSlug) ?? stage.Tint,
            Number = !isGold ? formatter.FormatPrice(lead.Row.Price) : isTraining ? (lead.Row.Price / divisor).ToString("N1", CultureInfo.InvariantCulture) : scale.Print(lead.Row.Price),
            Unit = !isGold ? null : text[isTraining ? "UnitPerExperience" : "UnitGold"].Value,
            ChangePercent = lead.Row.ChangeWindowPercent,
            ChangeWindow = text.OfWindow("StageChangeWindow", gameSlug, game.ChangeWindowDaysOf(listSlug)),
            Note = noteKey == "StageNoteMove" && lead.Row.ChangeWindowPercent is null ? lead.Row.Name : text.ForGame(noteKey, gameSlug, lead.Row.Name),
            Points = [.. lead.Row.Closes.Select(close => new ChartPoint(close.Date, close.Price / divisor / (isGold && !isTraining ? scale.Size : 1m)))],
            PointFormat = !isGold ? pageFormat : isTraining ? new StageNumberFormat(Decimals: 1) : scale.Format,
        };
    }

    /// <summary>What the stage does not say already.</summary>
    private List<ItemPriceListTile> BuildTiles(string gameSlug, int windowDays, List<PricedRow> rows, PricedRow? lead, bool isTraining)
    {
        var tiles = new List<ItemPriceListTile>();
        if (lead is null)
        {
            return tiles;
        }

        if (!isTraining && rows[0].Row.DailyValue is { } dailyValue)
        {
            tiles.Add(new ItemPriceListTile(text.ForGame("TileMostTraded", gameSlug), formatter.FormatCompactPrice(dailyValue), rows[0].Row.Name));
        }

        var changed = rows.Where(entry => entry != lead && entry.Row.ChangeWindowPercent is not null).Select(entry => entry.Row).ToList();
        if (changed.MaxBy(row => row.ChangeWindowPercent) is { ChangeWindowPercent: > 0m } risen && !(lead.Row.ChangeWindowPercent > risen.ChangeWindowPercent))
        {
            tiles.Add(new ItemPriceListTile(text.OfWindow("TileRise", gameSlug, windowDays), formatter.FormatChangePercent(risen.ChangeWindowPercent), risen.Name));
        }

        if (changed.MinBy(row => row.ChangeWindowPercent) is { ChangeWindowPercent: < 0m } fallen && !(lead.Row.ChangeWindowPercent < fallen.ChangeWindowPercent))
        {
            tiles.Add(new ItemPriceListTile(text.OfWindow("TileFall", gameSlug, windowDays), formatter.FormatChangePercent(fallen.ChangeWindowPercent), fallen.Name));
        }

        return tiles;
    }

    private ComparisonChart? BuildChart(string gameSlug, int windowDays, IReadOnlyList<ItemPriceListRowReadModel> rows)
    {
        var charted = rows.Where(row => row.Closes.Count >= SvgChartRenderer.MinimumPoints).Take(options.Value.ChartItemCount).ToList();
        var series = charted
            .Select((row, index) => new NamedSeries(
                row.Name,
                index + SvgChartRenderer.MinimumSlot,
                [.. row.Closes.Select(close => new ChartPoint(close.Date, close.Price / row.Closes[0].Price * ChartStart))]))
            .ToList();
        var rendering = SvgChartRenderer.Render(series, ChartUnit.IndexPoints, formatter);
        if (rendering.IsEmpty)
        {
            return null;
        }

        // The change is that of the line, so the legend and the drawing always agree.
        var legend = series
            .Select(line => new ComparisonChartLegendEntry(line.Slot, line.Name, formatter.FormatChangePercent(line.Points[^1].Value - ChartStart)))
            .ToList();
        var summary = text.OfWindow("ChartSummary", gameSlug, windowDays, string.Join(", ", legend.Select(entry => entry.Name + " " + entry.ChangeText)));
        return new ComparisonChart(rendering, legend, summary);
    }

    private List<ColumnDefinition> BuildColumns(string gameSlug, int windowDays, bool isTraining, bool isRankedByValue) => isTraining
        ?
        [
            new("name", text["ColumnItem"].Value),
            new("perExperience", text["ColumnPerExperience"].Value, Numeric: true),
            new("price", text["ColumnPrice"].Value, Numeric: true, Priority: 2),
            new("experience", text["ColumnExperience"].Value, Numeric: true, Priority: 3),
            new("highestLevel", text["ColumnHighestLevel"].Value, Numeric: true, Priority: 2),
            new("month", text["ColumnMonth"].Value, Numeric: true, Priority: 2),
            new("year", text.OfWindow("ColumnYear", gameSlug, windowDays), Numeric: true),
        ]
        :
        [
            new("name", text["ColumnItem"].Value),
            new("price", text["ColumnPrice"].Value, Numeric: true, Priority: isRankedByValue ? 2 : 1),
            new("month", text["ColumnMonth"].Value, Numeric: true, Priority: 2),
            new("year", text.OfWindow("ColumnYear", gameSlug, windowDays), Numeric: true),
            new("value", text.ForGame("ColumnDailyValue", gameSlug), Numeric: true, Priority: isRankedByValue ? 1 : 2),
            new("volume", text["ColumnDailyVolume"].Value, Numeric: true, Priority: 3),
        ];

    private DataTableRow BuildRow(ItemPriceListRowReadModel row, decimal experience, int experienceForHighestLevel)
    {
        var cells = new Dictionary<string, IHtmlContent>
        {
            ["name"] = Name(row),
            ["price"] = Encoded(formatter.FormatCompactPrice(row.Price)),
            ["month"] = Change(row.ChangeMonthPercent),
            ["year"] = Change(row.ChangeWindowPercent),
            ["value"] = row.DailyValue is { } value ? Encoded(formatter.FormatCompactPrice(value)) : formatter.MissingValueHtml(),
            ["volume"] = row.DailyVolume is { } volume
                ? Encoded(formatter.FormatCount((long)Math.Round(volume, MidpointRounding.AwayFromZero), CountContext.Table))
                : formatter.MissingValueHtml(),
        };
        if (experience > 0m)
        {
            cells["perExperience"] = Encoded(FormatPerExperience(row.Price / experience));
            cells["experience"] = Encoded(experience.ToString("0.##", CultureInfo.InvariantCulture));
            cells["highestLevel"] = Encoded(formatter.FormatCompactPrice(CostOfHighestLevel(new PricedRow(row, experience), experienceForHighestLevel)));
        }

        return new DataTableRow(cells);
    }

    private static decimal CostOfHighestLevel(PricedRow entry, int experienceForHighestLevel) =>
        Math.Ceiling(experienceForHighestLevel / entry.Experience) * entry.Row.Price;

    private string FormatPerExperience(decimal amount) => text["AmountPerExperience", amount.ToString("N1", CultureInfo.InvariantCulture)].Value;

    private IHtmlContent Change(decimal? changePercent)
    {
        var direction = formatter.GetChangeDirection(changePercent);
        if (direction == ChangeDirection.Missing)
        {
            return formatter.MissingValueHtml();
        }

        var span = new TagBuilder("span");
        span.AddCssClass(direction switch
        {
            ChangeDirection.Gain => "price-display__change price-display__change--gain",
            ChangeDirection.Loss => "price-display__change price-display__change--loss",
            _ => "price-display__change price-display__change--neutral",
        });
        span.InnerHtml.Append(formatter.FormatChangePercent(changePercent));
        return span;
    }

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

    private static HtmlString Encoded(string value) => new(System.Net.WebUtility.HtmlEncode(value));

    /// <param name="Row">The item and its prices.</param>
    /// <param name="Experience">What one item gives in the training method of the list; zero outside a training list.</param>
    private sealed record PricedRow(ItemPriceListRowReadModel Row, decimal Experience);
}
