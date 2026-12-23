using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;

/// <summary>Turns the most traded items of a game into its exchange board.</summary>
public sealed class ExchangeBoardBuilder(
    IDisplayFormatter formatter,
    IStringLocalizer<ItemPriceListModel> text,
    IOptions<ItemPriceListOptions> options)
{
    private const int LineWidth = 120;
    private const int LineHeight = 32;

    /// <summary>The list of a game that is ranked by the value traded, or null when it has none.</summary>
    public string? FindListSlug(string gameSlug) =>
        options.Value.Games.GetValueOrDefault(gameSlug)?.Lists.OrderBy(list => list.Value.SortOrder).FirstOrDefault(list => list.Value.IsRankedByValue).Key;

    /// <summary>The board, or null while the game has no trades. With <paramref name="maximumRows"/> it is an excerpt that leads to the whole list.</summary>
    public ExchangeBoardContent? Build(string gameSlug, string listSlug, ItemPriceListReadModel list, int? maximumRows = null)
    {
        ArgumentNullException.ThrowIfNull(list);
        if (list.Rows.Count == 0 || list.TotalDailyValue is not { } total)
        {
            return null;
        }

        var game = options.Value.Games[gameSlug];
        return new ExchangeBoardContent(
            text["BoardHeading", formatter.FormatCompactPrice(total)].Value,
            text["BoardNote", formatter.FormatCount(list.TotalItemCount, CountContext.Table), options.Value.VolumeWindowDays].Value,
            text.OfWindow("ColumnYear", gameSlug, game.ChangeWindowDaysOf(listSlug)),
            text.ForGame("ColumnDailyValue", gameSlug),
            [.. list.Rows.Take(maximumRows ?? list.Rows.Count).Select(row => BuildRow(row, game.UnitsPerTradedValue))],
            maximumRows is null ? null : new ChoiceItem(text.ForGame("BoardLink", gameSlug, list.Rows.Count), ItemPriceListReader.PathOf(gameSlug, listSlug)),
            game.Tint);
    }

    private ExchangeBoardRow BuildRow(ItemPriceListRowReadModel row, int unitsPerTradedValue)
    {
        Func<decimal, string> format = unitsPerTradedValue > 1 ? amount => formatter.FormatPrice(amount) : FormatPrice;
        var price = format(row.Price);
        var previous = row.MonthCloses.Count > 1 ? format(row.MonthCloses[^2]) : price;
        return new ExchangeBoardRow(
            row.Name,
            row.UrlPath,
            new ExchangeBoardFigure(price, SortValue(row.Price)),
            previous == price ? null : previous,
            SparklineRenderer.Render(row.MonthCloses, LineWidth, LineHeight),
            Change(row.ChangeMonthPercent),
            Change(row.ChangeWindowPercent),
            Amount(row.DailyVolume),
            Amount(row.DailyValue / unitsPerTradedValue));
    }

    /// <summary>Every digit, so that a small move shows. A currency of several coins is written with them.</summary>
    private static string FormatPrice(decimal price) => price.ToString("N0", CultureInfo.InvariantCulture);

    private static string? SortValue(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture);

    private ExchangeBoardFigure Amount(decimal? amount) => new(
        amount is { } value
            ? formatter.FormatCount((long)Math.Round(value, MidpointRounding.AwayFromZero), CountContext.Table)
            : formatter.FormatChangePercent(null),
        SortValue(amount));

    private ExchangeBoardFigure Change(decimal? percent) => new(
        formatter.FormatChangePercent(percent),
        SortValue(percent),
        formatter.GetChangeDirection(percent) switch
        {
            ChangeDirection.Gain => "change-figure--gain",
            ChangeDirection.Loss => "change-figure--loss",
            _ => null,
        });
}
