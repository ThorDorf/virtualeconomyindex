using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:game-sources}}</c>: where the prices of each open game come from, from configuration. A game that is not open yet is left
/// out, and so is one without a description, such as Counter-Strike 2, whose marketplaces are in <see cref="DataSourcesTableSource"/>.
/// </summary>
public sealed class GameSourcesTableSource(IGameListQuery gameListQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "game-sources";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        if (arguments.Count != 0)
        {
            return null;
        }

        var descriptions = table.Options.GameSources;
        var games = (await gameListQuery.GetAsync(cancellationToken)).Games.Where(game => descriptions.ContainsKey(game.Slug)).ToList();
        return games.Count == 0
            ? null
            : new TableBlockViewModel(
                table.Text("GameSourcesCaption"),
                [table.TextColumn("Game"), table.TextColumn("Source"), table.TextColumn("Taken", priority: 2), table.TextColumn("Frequency", priority: 2), table.TextColumn("Attribution", priority: 2)],
                [.. games.Select(game =>
                {
                    var description = descriptions[game.Slug];
                    return TableBlockFactory.Row(
                        false,
                        ("Game", table.Link(game.Name, $"/{game.Slug}/")),
                        ("Source", table.Link(description.Source, description.SourceUrl.Length == 0 ? null : description.SourceUrl)),
                        ("Taken", table.Plain(description.Taken)),
                        ("Frequency", table.Plain(description.Frequency)),
                        ("Attribution", table.Plain(description.Attribution)));
                })],
                table.Text("GameSourcesNote"));
    }
}
