using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.ShareBars;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Movers.List;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>The bars and item cards of a statistics page, from the same figures as its sentences.</summary>
public sealed partial class StatisticsPicturesBuilder(
    IStatisticsQuery statisticsQuery,
    IContainerListQuery containerListQuery,
    IMarketplaceListQuery marketplaceListQuery,
    IMoversQuery moversQuery,
    StatisticFigureText figureText,
    IDisplayFormatter formatter,
    IOptions<StatisticsPageOptions> options,
    IStringLocalizer<StatisticsTopicModel> text)
{
    private const string GameSlug = "cs2";
    private const int ContainerPageSize = 500;

    private int RowSize => options.Value.CardsPerRow;

    public async Task<StatisticsPictures> BuildAsync(StatisticsTopicDescriptor topic, StatisticsReadModel statistics, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(topic);
        ArgumentNullException.ThrowIfNull(statistics);

        var note = topic.Slug == StatisticsTopics.MarketplaceFees ? await UnconfirmedFeesAsync(cancellationToken) : null;
        var (bars, rows) = topic.Slug switch
        {
            StatisticsTopics.CasePrices => (Bars("cases-up-30-days", "cases-unchanged-30-days", "cases-down-30-days"), await CaseRowsAsync(cancellationToken)),
            StatisticsTopics.MostExpensiveSkins => (Bars("items-above-100", "items-above-1000", "items-above-10000"), await ExpensiveSkinRowsAsync(cancellationToken)),
            StatisticsTopics.MarketplaceFees => (await FeeBarsAsync(cancellationToken), []),
            StatisticsTopics.SkinPriceTrends => (Bars("gainers-share-30-days", "unchanged-share-30-days", "losers-share-30-days"), await MoverRowsAsync(cancellationToken)),
            _ => ([], (IReadOnlyList<StatisticsCardRow>)[]),
        };
        return new StatisticsPictures(text["Bars." + topic.Slug].Value, bars, note, [.. rows.Where(row => row.Items.Count > 0)]);

        // Shares are already of one hundred; the steps of a price are each part of the lowest one, and counts are parts of their sum.
        IReadOnlyList<ShareBar> Bars(params string[] names)
        {
            var figures = names.Select(name => (Name: name, Figure: statistics.Figures.First(figure => figure.Key == topic.Key(name)))).ToList();
            if (figures.Any(bar => bar.Figure.Value is null))
            {
                return [];
            }

            var values = figures.Select(bar => bar.Figure.Value!.Value).ToList();
            var whole = topic.Slug switch
            {
                StatisticsTopics.MostExpensiveSkins => values[0],
                StatisticsTopics.CasePrices => values.Sum(),
                _ => 100m,
            };
            return whole == 0m
                ? []
                : [.. figures.Select(bar => new ShareBar(text["Bar." + bar.Name].Value, 100m * bar.Figure.Value!.Value / whole, figureText.Format(bar.Figure)!))];
        }
    }

    private async Task<IReadOnlyList<ShareBar>> FeeBarsAsync(CancellationToken cancellationToken)
    {
        var confirmed = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces
            .Where(marketplace => marketplace.Fees.IsConfirmed)
            .Select(marketplace => (marketplace.Name, Percent: marketplace.Fees.Schedule.SellerFeePercent ?? UsualFee(marketplace.Fees.Notes.Seller), Varies: marketplace.Fees.Notes.Seller is not null, IsOnTop: marketplace.Fees.Schedule.FeeModel == MarketplaceFeeModel.SteamExact))
            .Where(marketplace => marketplace.Percent is not null)
            .Select(marketplace => (marketplace.Name, Fee: marketplace.Percent!.Value, marketplace.Varies, marketplace.IsOnTop))
            .OrderBy(marketplace => marketplace.Fee)
            .ThenBy(marketplace => marketplace.Name, StringComparer.Ordinal)
            .ToList();
        var highest = confirmed.Count == 0 ? 0m : confirmed.Max(marketplace => ShareOfPrice(marketplace.Fee, marketplace.IsOnTop));
        return
        [
            .. confirmed.Select(marketplace => new ShareBar(
                marketplace.Name,
                highest == 0m ? 0m : 100m * ShareOfPrice(marketplace.Fee, marketplace.IsOnTop) / highest,
                marketplace.IsOnTop ? text["FeeOnTop", formatter.FormatSharePercent(marketplace.Fee)].Value
                : marketplace.Varies ? text["UsualFee", formatter.FormatSharePercent(marketplace.Fee)].Value
                : formatter.FormatSharePercent(marketplace.Fee))),
        ];

        // A fee on top of what the seller asks is a smaller part of what the buyer pays; the bars compare that part.
        static decimal ShareOfPrice(decimal fee, bool isOnTop) => isOnTop ? 100m * fee / (100m + fee) : fee;
    }

    private async Task<string?> UnconfirmedFeesAsync(CancellationToken cancellationToken)
    {
        var names = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces
            .Where(marketplace => !marketplace.Fees.IsConfirmed || (marketplace.Fees.Schedule.SellerFeePercent is null && UsualFee(marketplace.Fees.Notes.Seller) is null))
            .Select(marketplace => marketplace.Name)
            .ToList();
        return names.Count == 0 ? null : text["FeesMissing", string.Join(", ", names)].Value;
    }

    /// <summary>The rate a note about a varying fee opens with, such as "8% (6% on high-value items)"; null for a range or a text.</summary>
    internal static decimal? UsualFee(string? note) =>
        note is not null && UsualFeePattern().Match(note) is { Success: true } match
            ? decimal.Parse(match.Groups[1].ValueSpan, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
            : null;

    [GeneratedRegex(@"^(\d+(?:\.\d+)?)%(?: \(|,|$)")]
    private static partial Regex UsualFeePattern();

    private async Task<IReadOnlyList<StatisticsCardRow>> CaseRowsAsync(CancellationToken cancellationToken)
    {
        var list = await containerListQuery.GetAsync(
            GameSlug, ContainerType.Case, ContainerListSort.PriceDescending, new PagedRequest(1, ContainerPageSize), cancellationToken);
        var cards = (list?.Containers ?? [])
            .Where(container => container.ReferencePrice is not null)
            .Select(container => new ItemGridEntry(
                container.ItemName,
                ItemPageBodyBuilder.ItemPath(GameSlug, container.Slug),
                container.ImageSourceUrl,
                container.ReferencePrice!.Amount,
                container.ChangePercent30Days,
                text["Window30Days"].Value))
            .ToList();

        // Fewer cases than two rows hold would stand in both.
        return cards.Count < 2 * RowSize
            ? [new(text["Row.cases"].Value, null, cards)]
            : [new(text["Row.dearest-cases"].Value, null, [.. cards.Take(RowSize)]), new(text["Row.cheapest-cases"].Value, null, [.. cards.TakeLast(RowSize).Reverse()])];
    }

    private async Task<IReadOnlyList<StatisticsCardRow>> ExpensiveSkinRowsAsync(CancellationToken cancellationToken)
    {
        var items = await statisticsQuery.GetMostExpensiveSkinsAsync(options.Value.RankingSize, cancellationToken);
        return
        [
            new(text["Row.dearest-skins", items.Count].Value, null, [.. items.Select(item => new ItemGridEntry(
                item.ItemName,
                ItemPageBodyBuilder.VersionPath(ItemPageBodyBuilder.ItemPath(GameSlug, item.ItemSlug), item.VariantLabel, item.VariantSlug),
                item.ImageSourceUrl,
                item.Price.Amount,
                Note: VariantLabels.Shown(item.VariantLabel),
                WatchPath: ItemGridEntry.NotWatchable))]),
        ];
    }

    private async Task<IReadOnlyList<StatisticsCardRow>> MoverRowsAsync(CancellationToken cancellationToken)
    {
        return
        [
            new(text["Row.gainers"].Value, MoversPaths.Gainers(GameSlug), await ReadAsync(MoversDirection.Gainers)),
            new(text["Row.losers"].Value, MoversPaths.Losers(GameSlug), await ReadAsync(MoversDirection.Losers)),
        ];

        async Task<IReadOnlyList<ItemGridEntry>> ReadAsync(MoversDirection direction) =>
        [
            .. ((await moversQuery.GetAsync(GameSlug, MoversWindowKeys.Days30, direction, cancellationToken))?.Rows ?? []).Where(row => StatisticsTopics.IsSkin(row.ItemClassKey)).Take(RowSize).Select(row => new ItemGridEntry(
                row.ItemName,
                MoversPaths.Mover(GameSlug, row, MoversWindowKeys.Days30),
                row.ImageSourceUrl,
                row.Price.Amount,
                row.ChangePercent,
                text["Window30Days"].Value,
                Note: VariantLabels.Shown(row.VariantLabel),
                WatchPath: ItemPageBodyBuilder.VariantPath(GameSlug, row.ItemSlug, row.VariantSlug))),
        ];
    }
}
