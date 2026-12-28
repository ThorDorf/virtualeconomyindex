using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Games.Markets;
using VirtualEconomyIndex.Web.Pages.Indexes;
using VirtualEconomyIndex.Web.Pages.Items.Worth;

namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>Reads what stands on the home page: the games with their sets, famous items, the moves of the week and ways to make money.</summary>
public sealed class HomeStageBuilder(
    GameFaces gameFaces,
    GearSetReader gearSetReader,
    GameHubItemReader itemReader,
    MoneyReader moneyReader,
    IWeeklyMovesQuery movesQuery,
    IDisplayFormatter formatter,
    TimeProvider timeProvider,
    IOptions<HomeShellOptions> options)
{
    /// <summary>Every game in the order of <paramref name="games"/>.</summary>
    public async Task<IReadOnlyList<HomeGame>> BuildGamesAsync(IReadOnlyList<GameListEntryReadModel> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var faces = await gameFaces.GetAsync(cancellationToken);
        var sets = (await gearSetReader.ReadAsync(cancellationToken)).Where(gearSetReader.IsLeading).ToLookup(set => set.GameSlug, StringComparer.Ordinal);
        return [.. games.Select(game =>
        {
            var face = faces.GetValueOrDefault(game.Slug) ?? GameFace.None;
            var star = CreateStar(face.Showpiece);
            var set = sets[game.Slug].FirstOrDefault();
            var position = options.Value.TilePicturePositions.GetValueOrDefault(game.Slug);
            var picture = set is { Pictures.Count: > 0 } ? set.Pictures[Math.Min(position, set.Pictures.Count - 1)] : star?.ImageKey ?? face.ImageKey;
            return new HomeGame(game.Slug, game.Name, HomeModel.GameHubPath(game.Slug), picture, set, star) { CurrencyCode = game.NativeCurrencyCode };
        })];
    }

    /// <summary>The items every player knows, each with the name of its game.</summary>
    public async Task<IReadOnlyList<GameHubItem>> BuildFamousAsync(IReadOnlyList<HomeGame> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var result = new List<GameHubItem>();
        foreach (var entry in options.Value.FamousItems.Select(entry => entry.Split('/')))
        {
            if (games.FirstOrDefault(game => game.Slug == entry[0]) is { } game
                && (await itemReader.ReadNamedAsync(game.Slug, [entry[1]], game.CurrencyCode ?? CurrencyCode.UnitedStatesDollar.Value, cancellationToken)) is [var item, ..])
            {
                result.Add(item with { Detail = game.Name, GameSlug = game.Slug });
            }
        }

        return result;
    }

    /// <summary>The largest rise and the largest fall of every game in a week, without what costs next to nothing.</summary>
    public async Task<GameHubMoves?> BuildMovesAsync(IReadOnlyList<HomeGame> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var settings = options.Value;
        var names = games.ToDictionary(game => game.Slug, game => game.Name, StringComparer.Ordinal);
        var moves = (await movesQuery.GetAsync(timeProvider.GetUtcNow().UtcDateTime.AddHours(-settings.MoveMaximumAgeHours), cancellationToken))
            .Where(move => names.ContainsKey(move.GameSlug) && Math.Abs(move.ChangePercent) <= settings.MoveMaximumChangePercent)
            .GroupBy(move => move.GameSlug)
            .SelectMany(Notable)
            .ToList();
        var up = Largest(MoversDirection.Gainers);
        var down = Largest(MoversDirection.Losers);
        return up.Count == 0 || down.Count == 0 ? null : new GameHubMoves(IsWeek: true, up, down);

        IEnumerable<WeeklyMoveReadModel> Notable(IGrouping<string, WeeklyMoveReadModel> game)
        {
            if (game.First().CurrencyCode == CurrencyCode.UnitedStatesDollar.Value)
            {
                return game.Where(move => move.Price >= settings.MoveMinimumPrice);
            }

            var byValue = game.OrderBy(move => move.ListedValue).ToList();
            return byValue.Skip((int)(byValue.Count * settings.MoveMinimumRank));
        }

        List<GameHubItem> Largest(MoversDirection direction) =>
            [.. moves
                .Where(move => move.Direction == direction)
                .GroupBy(move => move.GameSlug)
                .Select(game => game.MaxBy(move => Math.Abs(move.ChangePercent))!)
                .OrderByDescending(move => Math.Abs(move.ChangePercent))
                .Take(settings.MoveCount)
                .Select(move => new GameHubItem(
                    KnownItemName.Of(move.ItemName),
                    names[move.GameSlug],
                    move.PagePath,
                    move.ImageSourceUrl,
                    formatter.FormatShortPrice(move.Price, move.CurrencyCode),
                    move.ChangePercent)
                {
                    CardPriceText = formatter.FormatCardPrice(move.Price, move.CurrencyCode),
                    GameSlug = move.GameSlug,
                })];
    }

    /// <summary>What a player can gain with today.</summary>
    public async Task<IReadOnlyList<MoneyList>> BuildMoneyAsync(IReadOnlyList<HomeGame> games, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(games);
        var result = new List<MoneyList>();
        foreach (var slug in options.Value.MoneyGames)
        {
            if (games.FirstOrDefault(game => game.Slug == slug) is { } game
                && await moneyReader.ReadAsync(slug, game.Name, options.Value.MoneyCount, cancellationToken) is { } list)
            {
                result.Add(list);
            }
        }

        return result;
    }

    private HomeStar? CreateStar(GameShowpieceReadModel? showpiece) =>
        showpiece is null || ItemDrawing.RealPicture(showpiece.ImageSourceUrl) is not { Length: > 0 } picture
            ? null
            : new HomeStar(
                KnownItemName.Of(showpiece.ItemName),
                showpiece.IsItemPageServed ? HomeModel.ItemPath(showpiece.GameSlug, showpiece.ItemSlug) : HomeModel.GameHubPath(showpiece.GameSlug),
                picture,
                formatter.FormatPrice(showpiece.Price, showpiece.CurrencyCode),
                formatter.FormatCardPrice(showpiece.Price, showpiece.CurrencyCode));
}
