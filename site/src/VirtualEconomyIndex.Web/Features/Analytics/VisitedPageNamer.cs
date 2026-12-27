using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Web.Components.GamesMenu;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Turns the addresses of pages into names and pictures: <c>/osrs/items/abyssal-whip/</c> is "Abyssal whip", Old School RuneScape.</summary>
public sealed class VisitedPageNamer(MySqlDataSource dataSource, IOptions<GamesMenuOptions> games, IStringLocalizer<VisitedPageNamer> text)
{
    private const string ItemsSegment = "items";
    private const string GameStatement = "SELECT slug, name FROM games";

    private const string ItemStatement =
        "SELECT g.slug, i.slug, i.name, i.image_source_url FROM items i JOIN games g ON g.identifier = i.game_identifier WHERE (g.slug, i.slug) IN ";

    public async Task<IReadOnlyDictionary<string, VisitedPageName>> NameAsync(IEnumerable<string> paths, CancellationToken cancellationToken)
    {
        var pages = paths.Distinct(StringComparer.Ordinal).ToDictionary(path => path, path => path.Split('/', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var gameNames = new Dictionary<string, string>(StringComparer.Ordinal);
        await using (var command = new MySqlCommand(GameStatement, connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                gameNames[reader.GetString(0)] = reader.GetString(1);
            }
        }

        var items = await ReadItemsAsync(connection, pages.Values.Where(IsItem).Select(page => (page[0], page[2])).Distinct().ToList(), cancellationToken);
        return pages.ToDictionary(page => page.Key, page => NameOf(page.Value, gameNames, items), StringComparer.Ordinal);
    }

    private static bool IsItem(string[] segments) => segments.Length >= 3 && segments[1] == ItemsSegment;

    private static async Task<Dictionary<(string Game, string Item), (string Name, string? ImageKey)>> ReadItemsAsync(
        MySqlConnection connection,
        List<(string Game, string Item)> slugs,
        CancellationToken cancellationToken)
    {
        var items = new Dictionary<(string Game, string Item), (string Name, string? ImageKey)>();
        if (slugs.Count == 0)
        {
            return items;
        }

        var places = "(" + string.Join(", ", slugs.Select((_, index) => string.Create(CultureInfo.InvariantCulture, $"(@game{index}, @item{index})"))) + ")";
#pragma warning disable CA2100 // Only the numbered parameter names are put into the statement.
        await using var command = new MySqlCommand(ItemStatement + places, connection);
#pragma warning restore CA2100
        for (var index = 0; index < slugs.Count; index++)
        {
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@game{index}"), slugs[index].Game);
            command.Parameters.AddWithValue(string.Create(CultureInfo.InvariantCulture, $"@item{index}"), slugs[index].Item);
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items[(reader.GetString(0), reader.GetString(1))] = (reader.GetString(2), await reader.IsDBNullAsync(3, cancellationToken) ? null : reader.GetString(3));
        }

        return items;
    }

    private static string Words(string segment)
    {
        var words = segment.Replace('-', ' ');
        return words.Length == 0 ? words : char.ToUpperInvariant(words[0]) + words[1..];
    }

    private VisitedPageName NameOf(
        string[] segments,
        Dictionary<string, string> gameNames,
        Dictionary<(string Game, string Item), (string Name, string? ImageKey)> items)
    {
        if (segments.Length == 0)
        {
            return new VisitedPageName(text["FrontPage"].Value, null, null);
        }

        if (!gameNames.TryGetValue(segments[0], out var gameName))
        {
            return new VisitedPageName(Words(segments[^1]), segments.Length == 1 ? null : Words(segments[0]), null);
        }

        var gamePicture = games.Value.Games.GetValueOrDefault(segments[0])?.Picture;
        if (segments.Length == 1)
        {
            return new VisitedPageName(gameName, text["StartPage"].Value, gamePicture);
        }

        if (IsItem(segments) && items.TryGetValue((segments[0], segments[2]), out var item))
        {
            var variant = segments.Length > 3 ? ", " + string.Join(", ", segments[3..].Select(Words)) : string.Empty;
            return new VisitedPageName(item.Name, gameName + variant, item.ImageKey);
        }

        return new VisitedPageName(Words(segments[^1]), gameName, gamePicture);
    }
}
