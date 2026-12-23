using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using ChangeDirection = VirtualEconomyIndex.Web.Components.Formatting.ChangeDirection;

namespace VirtualEconomyIndex.Web.Pages.SealedBoxes.List;

/// <summary>Turns a product with its prices into its row.</summary>
public sealed class SealedBoxRowBuilder(
    IDisplayFormatter formatter,
    PriceConfirmationRule confirmationRule,
    IOptions<SealedBoxOptions> options,
    TimeProvider timeProvider)
{
    public const int LineWidth = 160;
    public const int LineHeight = 32;

    private const int LinePadding = 2;

    /// <param name="gameSlug">The game.</param>
    /// <param name="item">The product; it has a price.</param>
    /// <param name="product">What its attributes say.</param>
    /// <param name="box">Its set, version and shop price.</param>
    /// <param name="historyDays">The days the shared time axis covers.</param>
    public SealedBoxRow Build(string gameSlug, ItemListItemReadModel item, SealedTradingCardProduct product, SealedBox box, int historyDays)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(box);
        var price = item.ReferencePrice!.Amount;
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var past = item.Sparkline.Where(point => point.Date < today && point.Value > 0m).ToList();
        List<SparklinePointReadModel> points = [.. past, new SparklinePointReadModel(today, price)];
        var change = past.Count == 0 ? (decimal?)null : (price / past[0].Value - 1m) * 100m;
        if (change is { } move && !confirmationRule.IsConfirmed(move, [.. points.Select(point => point.Value)]))
        {
            change = null;
        }

        var priceText = formatter.FormatPrice(price);
        var previousText = past.Count == 0 ? priceText : formatter.FormatPrice(past[^1].Value);
        return new SealedBoxRow(
            box.SetName,
            string.Join(" · ", new[] { box.VersionName, product.SetReleasedOn?.ToString("MMM yyyy", CultureInfo.InvariantCulture) }.Where(text => !string.IsNullOrEmpty(text))),
            ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug),
            product.SetReleasedOn?.DayNumber.ToString(CultureInfo.InvariantCulture),
            past.Count < 2 ? null : LineOf(points, today.AddDays(1 - historyDays), historyDays),
            new ExchangeBoardFigure(priceText, SortValue(price)),
            previousText == priceText ? null : previousText,
            change is null
                ? new ExchangeBoardFigure(string.Empty, null)
                : new ExchangeBoardFigure(formatter.FormatChangePercent(change), SortValue(change), formatter.GetChangeDirection(change) switch
                {
                    ChangeDirection.Gain => "change-figure--gain",
                    ChangeDirection.Loss => "change-figure--loss",
                    _ => null,
                }),
            new ExchangeBoardFigure(box.ShopPrice is { } shopPrice ? formatter.FormatPrice(shopPrice) : string.Empty, SortValue(box.ShopPrice)),
            RatioOf(price, box.ShopPrice));
    }

    private static ExchangeBoardFigure RatioOf(decimal price, decimal? shopPrice)
    {
        if (shopPrice is not { } original)
        {
            return new ExchangeBoardFigure(string.Empty, null);
        }

        var ratio = price / original;
        return new ExchangeBoardFigure(ratio.ToString(ratio < 9.95m ? "0.0" : "0", CultureInfo.InvariantCulture) + "×", SortValue(ratio));
    }

    /// <summary>One point for every few days, counted back from today, so that the line ends at the price beside it.</summary>
    private string LineOf(IReadOnlyList<SparklinePointReadModel> points, DateOnly firstDay, int historyDays)
    {
        var last = points[^1].Date;
        var drawn = points
            .GroupBy(point => (last.DayNumber - point.Date.DayNumber) / options.Value.DaysPerPoint)
            .Select(group => group.Last())
            .ToList();
        if (drawn[0] != points[0])
        {
            drawn.Insert(0, points[0]);
        }

        var (low, high) = (drawn.Min(point => point.Value), drawn.Max(point => point.Value));
        return string.Join(' ', drawn.Select(point =>
        {
            var x = LinePadding + ((decimal)(point.Date.DayNumber - firstDay.DayNumber) / Math.Max(1, historyDays - 1) * (LineWidth - (2 * LinePadding)));
            var y = high == low ? LineHeight / 2m : LinePadding + ((high - point.Value) / (high - low) * (LineHeight - (2 * LinePadding)));
            return string.Create(CultureInfo.InvariantCulture, $"{x:0.#},{y:0.#}");
        }));
    }

    private static string? SortValue(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture);
}
