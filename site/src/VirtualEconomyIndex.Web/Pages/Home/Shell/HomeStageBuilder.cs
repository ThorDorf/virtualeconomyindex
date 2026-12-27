using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Components.PriceTape;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Worth;
using VirtualEconomyIndex.Web.Pages.Movers.List;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>Reads what stands on the home page: the games with their best known items, the moving prices, and what a sum of money buys.</summary>
public sealed class HomeStageBuilder(
    GameFaces gameFaces,
    IMoversOverviewQuery moversQuery,
    IMarketMapQuery marketMapQuery,
    IDisplayFormatter formatter,
    IOptions<MoversListOptions> moversOptions,
    IOptions<HomeShellOptions> options)
{
    private const int DaysInWeek = 7;

    /// <summary>Every game in the order of <paramref name="games"/>.</summary>
    public async Task<IReadOnlyList<HomeGame>> BuildGamesAsync(IReadOnlyList<GameListEntryReadModel> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var faces = await gameFaces.GetAsync(cancellationToken);
        return [.. games.Select(game =>
        {
            var face = faces.GetValueOrDefault(game.Slug) ?? GameFace.None;
            var star = CreateStar(face.Showpiece);
            return new HomeGame(game.Slug, game.Name, HomeModel.GameHubPath(game.Slug), face.ImageKey ?? star?.ImageKey, face.FillsTile, face.LightHue, star);
        })];
    }

    /// <summary>The best known items, then the largest moves of this week, one game after the other.</summary>
    public async Task<IReadOnlyList<PriceTapeEntry>> BuildTapeAsync(IReadOnlyList<HomeGame> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var stars = games.Select(game => game.Star).OfType<HomeStar>().Where(star => star.ChangePercent is not null).ToList();
        var starPaths = stars.Select(star => star.Path).ToHashSet(StringComparer.Ordinal);
        var overview = await moversQuery.GetAsync(moversOptions.Value.OverviewItemsPerDirection, moversOptions.Value.OverviewWallItemCount, cancellationToken);
        var moves = overview.Games
            .Where(game => game.WindowKey == options.Value.TapeWindowKey)
            .SelectMany(game => game.Gainers.Take(1).Concat(game.Losers.Take(1)).Select((item, rank) => (Game: game, Item: item, Rank: rank)))
            .Where(move => ItemDrawing.RealPicture(move.Item.ImageSourceUrl) is { Length: > 0 } && move.Item.ItemName.Length <= options.Value.TapeNameMaximumLength)
            .Where(move => !starPaths.Contains(move.Item.ContainerPagePath ?? HomeModel.ItemPath(move.Game.Slug, move.Item.ItemSlug)))
            .OrderBy(move => move.Rank)
            .Select(move => new PriceTapeEntry(
                KnownItemName.Of(move.Item.ItemName),
                ItemPageBodyBuilder.VersionPath(move.Item.ContainerPagePath ?? HomeModel.ItemPath(move.Game.Slug, move.Item.ItemSlug), move.Item.VariantLabel, move.Item.VariantSlug, move.Game.WindowKey),
                move.Item.ImageSourceUrl!,
                formatter.FormatShortPrice(move.Item.Price, move.Game.NativeCurrencyCode),
                move.Item.ChangePercent));
        return
        [
            .. stars
                .Select(star => new PriceTapeEntry(star.Name, star.Path, star.ImageKey, star.PriceText, star.ChangePercent))
                .Concat(moves)
                .DistinctBy(entry => entry.Path),
        ];
    }

    /// <summary>For every game priced in dollars, items over the whole range of prices, so that any sum finds one.</summary>
    public async Task<IReadOnlyList<HomeBudgetGame>> BuildBudgetAsync(IReadOnlyList<GameListEntryReadModel> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var result = new List<HomeBudgetGame>();
        foreach (var game in games.Where(game => game.NativeCurrencyCode is null))
        {
            var items = (await marketMapQuery.GetAsync(game.Slug, options.Value.BudgetCandidateCount, cancellationToken))
                .Where(item => ItemDrawing.RealPicture(item.ImageSourceUrl) is { Length: > 0 }
                    && KnownItemName.Of(item.Name).Length <= options.Value.BudgetNameMaximumLength
                    && item.Price.Amount >= options.Value.BudgetMinimumPrice)
                .ToList();
            var chosen = SpreadOverPrices(items);
            if (chosen.Count == 0)
            {
                continue;
            }

            var shown = chosen.LastOrDefault(item => item.Price.Amount <= options.Value.BudgetStartAmount);
            result.Add(new HomeBudgetGame(game.Name, [.. chosen.Select(item => new HomeBudgetItem(
                KnownItemName.Of(item.Name),
                item.PagePath,
                item.ImageSourceUrl!,
                item.Price.Amount,
                formatter.FormatPrice(item.Price.Amount, item.Price.CurrencyCode),
                ReferenceEquals(item, shown) ? (int)(options.Value.BudgetStartAmount / item.Price.Amount) : 0))]));
        }

        return result;
    }

    /// <summary>The items come by listed value; of each step of prices the first is the one players know best.</summary>
    private List<MarketMapItemReadModel> SpreadOverPrices(List<MarketMapItemReadModel> items) =>
        [.. items
            .GroupBy(item => (int)Math.Floor(Math.Log10((double)item.Price.Amount) * options.Value.BudgetStepsPerTenfold))
            .Select(step => step.First())
            .OrderBy(item => item.Price.Amount)];

    private HomeStar? CreateStar(GameShowpieceReadModel? showpiece)
    {
        if (showpiece is null || ItemDrawing.RealPicture(showpiece.ImageSourceUrl) is not { Length: > 0 } picture)
        {
            return null;
        }

        var days = EveryDay(showpiece.Closes);
        var lowest = days.Count == 0 ? 0m : days.Min();
        var highest = days.Count == 0 ? 0m : days.Max();
        var moved = days.Count > DaysInWeek && lowest > 0m && highest / lowest >= options.Value.LineMinimumRatio;
        var weekAgo = days.Count > DaysInWeek ? days[^(DaysInWeek + 1)] : 0m;
        return new HomeStar(
            KnownItemName.Of(showpiece.ItemName),
            showpiece.IsItemPageServed ? HomeModel.ItemPath(showpiece.GameSlug, showpiece.ItemSlug) : HomeModel.GameHubPath(showpiece.GameSlug),
            picture,
            formatter.FormatPrice(showpiece.Price, showpiece.CurrencyCode),
            weekAgo > 0m ? (showpiece.Price - weekAgo) / weekAgo * 100m : null,
            moved ? [.. days.Select(price => (int)Math.Round((price - lowest) / (highest - lowest) * 100m))] : [],
            moved ? [.. days.Select(price => formatter.FormatPrice(price, showpiece.CurrencyCode))] : [])
        {
            CardPriceText = formatter.FormatCardPrice(showpiece.Price, showpiece.CurrencyCode),
        };
    }

    /// <summary>One price for every day: a day without a close keeps the price of the day before.</summary>
    private static List<decimal> EveryDay(IReadOnlyList<SparklinePointReadModel> closes)
    {
        var days = new List<decimal>();
        for (var index = 0; index < closes.Count; index++)
        {
            var next = index + 1 < closes.Count ? closes[index + 1].Date.DayNumber : closes[index].Date.DayNumber + 1;
            days.AddRange(Enumerable.Repeat(closes[index].Value, next - closes[index].Date.DayNumber));
        }

        return days;
    }
}
