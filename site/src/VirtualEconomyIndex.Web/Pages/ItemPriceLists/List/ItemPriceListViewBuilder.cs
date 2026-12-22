using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Turns a price list into its headline figures, chart and table. A training list is ordered by the cost of one point of experience.</summary>
public sealed class ItemPriceListViewBuilder(
    IDisplayFormatter formatter,
    IStringLocalizer<ItemPriceListModel> text,
    IOptions<ItemPriceListOptions> options)
{
    private const decimal ChartStart = 100m;

    public ItemPriceListView Build(string gameSlug, string listSlug, ItemPriceListReadModel list)
    {
        ArgumentNullException.ThrowIfNull(list);

        var game = options.Value.Games[gameSlug];
        var definition = game.Lists[listSlug];
        var experiences = definition.Items
            .Where(item => item.Experience is > 0m)
            .ToDictionary(item => item.Name, item => item.Experience!.Value * definition.ExperienceMultiplier, StringComparer.OrdinalIgnoreCase);
        var isTraining = experiences.Count > 0;

        // An item without an experience value has no place in a training list.
        var rows = list.Rows
            .Where(row => !isTraining || experiences.ContainsKey(row.Name))
            .Select(row => (Row: row, Experience: isTraining ? experiences[row.Name] : 0m))
            .ToList();
        if (isTraining)
        {
            rows = [.. rows.OrderBy(entry => entry.Row.Price / entry.Experience)];
        }

        return new ItemPriceListView(
            BuildTiles(rows, isTraining, gameSlug),
            BuildChart(list.Rows),
            BuildColumns(isTraining, definition.Items.Count == 0, gameSlug),
            [.. rows.Select(entry => BuildRow(entry.Row, entry.Experience, game.ExperienceForHighestLevel))],
            [.. game.Lists
                .Where(other => other.Key != listSlug)
                .OrderBy(other => other.Value.SortOrder)
                .Select(other => new ItemPriceListLink(text[other.Key + ".LinkText"].Value, ItemPriceListReader.PathOf(gameSlug, other.Key)))]);
    }

    private List<ItemPriceListTile> BuildTiles(List<(ItemPriceListRowReadModel Row, decimal Experience)> rows, bool isTraining, string gameSlug)
    {
        var tiles = new List<ItemPriceListTile>();
        if (isTraining && rows.Count > 0)
        {
            var (cheapest, experience) = rows[0];
            tiles.Add(new ItemPriceListTile(text["TileCheapestExperience"].Value, FormatPerExperience(cheapest.Price / experience), cheapest.Name));
        }
        else if (rows.Count > 0 && rows[0].Row.DailyValue is { } dailyValue)
        {
            tiles.Add(new ItemPriceListTile(text.ForGame("TileMostTraded", gameSlug), formatter.FormatCompactPrice(dailyValue), rows[0].Row.Name));
        }

        var changed = rows.Select(entry => entry.Row).Where(row => row.ChangeYearPercent is not null).ToList();
        if (changed.MaxBy(row => row.ChangeYearPercent) is { ChangeYearPercent: > 0m } risen)
        {
            tiles.Add(new ItemPriceListTile(text["TileRise"].Value, formatter.FormatChangePercent(risen.ChangeYearPercent), risen.Name));
        }

        if (changed.MinBy(row => row.ChangeYearPercent) is { ChangeYearPercent: < 0m } fallen)
        {
            tiles.Add(new ItemPriceListTile(text["TileFall"].Value, formatter.FormatChangePercent(fallen.ChangeYearPercent), fallen.Name));
        }

        return tiles;
    }

    private ComparisonChart? BuildChart(IReadOnlyList<ItemPriceListRowReadModel> rows)
    {
        var charted = rows.Where(row => row.Closes.Count >= SvgChartRenderer.MinimumPoints).ToList();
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
        var summary = text["ChartSummary", string.Join(", ", legend.Select(entry => entry.Name + " " + entry.ChangeText))].Value;
        return new ComparisonChart(rendering, legend, summary);
    }

    private List<ColumnDefinition> BuildColumns(bool isTraining, bool isRankedByValue, string gameSlug) => isTraining
        ?
        [
            new("name", text["ColumnItem"].Value),
            new("perExperience", text["ColumnPerExperience"].Value, Numeric: true),
            new("price", text["ColumnPrice"].Value, Numeric: true, Priority: 2),
            new("experience", text["ColumnExperience"].Value, Numeric: true, Priority: 3),
            new("highestLevel", text["ColumnHighestLevel"].Value, Numeric: true, Priority: 2),
            new("month", text["ColumnMonth"].Value, Numeric: true, Priority: 2),
            new("year", text["ColumnYear"].Value, Numeric: true),
        ]
        :
        [
            new("name", text["ColumnItem"].Value),
            new("price", text["ColumnPrice"].Value, Numeric: true, Priority: isRankedByValue ? 2 : 1),
            new("month", text["ColumnMonth"].Value, Numeric: true, Priority: 2),
            new("year", text["ColumnYear"].Value, Numeric: true),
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
            ["year"] = Change(row.ChangeYearPercent),
            ["value"] = row.DailyValue is { } value ? Encoded(formatter.FormatCompactPrice(value)) : formatter.MissingValueHtml(),
            ["volume"] = row.DailyVolume is { } volume
                ? Encoded(formatter.FormatCount((long)Math.Round(volume, MidpointRounding.AwayFromZero), CountContext.Table))
                : formatter.MissingValueHtml(),
        };
        if (experience > 0m)
        {
            cells["perExperience"] = Encoded(FormatPerExperience(row.Price / experience));
            cells["experience"] = Encoded(experience.ToString("0.##", CultureInfo.InvariantCulture));
            cells["highestLevel"] = Encoded(formatter.FormatCompactPrice(Math.Ceiling(experienceForHighestLevel / experience) * row.Price));
        }

        return new DataTableRow(cells);
    }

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
}
