using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;

/// <summary>
/// The editions or finishes of one drawn trading card side by side, each with its own price and price line, and the gap between
/// the cheapest and the dearest. Null for a card with one price and for every other item.
/// </summary>
public sealed class TradingCardEditionsSection(
    TradingCardFactory tradingCards,
    IPriceHistoryQuery priceHistoryQuery,
    IStringLocalizer<TradingCardEditionsSection> text,
    IDisplayFormatter formatter,
    IOptions<ItemPriceHistoryOptions> historyOptions,
    TimeProvider timeProvider) : IPageSection<ItemPageContext>
{
    /// <summary>From here on the gap is also told as "times the price"; below it the difference says enough.</summary>
    private const decimal MinimumRatio = 1.5m;

    public int Order => 340;

    public string PartialPath => "~/Pages/Items/TradingCardDetails/_TradingCardEditions.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        var priced = item.Variants.Where(variant => variant.ReferencePrice is { Amount: > 0m }).ToList();
        if (priced.Count < 2
            || !ItemHistoryRanges.TryGetDays(context.Range, historyOptions.Value.MaximumDays, out var days)
            || tradingCards.Create(item.Game.Slug, item.Item.AttributesJson, [], itemName: item.Item.Name, imageSourceUrl: item.Item.ImageSourceUrl) is not { Picture: null } card)
        {
            return null;
        }

        var window = ChartSeriesWindow.Create(timeProvider.GetUtcNow().UtcDateTime, days);
        var pockets = new List<TradingCardPocket>();
        foreach (var variant in priced)
        {
            var history = await priceHistoryQuery.GetAsync(
                variant.Identifier,
                marketplaceIdentifier: null,
                window.FromUtc,
                window.ToUtc,
                PriceHistoryGranularity.Daily,
                cancellationToken);
            var closes = (history?.Points ?? []).OrderBy(point => point.PeriodStartUtc).Select(point => point.Close).ToList();
            pockets.Add(new TradingCardPocket(card with { DailyCloses = closes }, variant.ReferencePrice!.Amount, variant.ChangePercent30Days, Label: variant.Label));
        }

        var lowest = priced.MinBy(variant => variant.ReferencePrice!.Amount)!;
        var highest = priced.MaxBy(variant => variant.ReferencePrice!.Amount)!;
        return new TradingCardEditionsModel(
            text.ForGame("Heading", item.Game.Slug),
            DescribeGap((lowest.Label, lowest.ReferencePrice!.Amount), (highest.Label, highest.ReferencePrice!.Amount)),
            pockets);
    }

    private string? DescribeGap((string Label, decimal Amount) lowest, (string Label, decimal Amount) highest)
    {
        if (highest.Amount == lowest.Amount)
        {
            return null;
        }

        var difference = formatter.FormatPrice(highest.Amount - lowest.Amount);
        var ratio = highest.Amount / lowest.Amount;
        return ratio < MinimumRatio
            ? text["Gap", highest.Label, difference, lowest.Label].Value
            : text["GapWithRatio", highest.Label, difference, lowest.Label, ratio.ToString(ratio < 10m ? "0.#" : "0", CultureInfo.InvariantCulture)].Value;
    }
}

/// <summary>The model of <c>_TradingCardEditions.cshtml</c>.</summary>
public sealed record TradingCardEditionsModel(string Heading, string? GapText, IReadOnlyList<TradingCardPocket> Pockets);
