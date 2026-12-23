using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class GameSourcesTableSourceTests
{
    [Fact]
    public async Task Only_open_games_with_a_description_are_listed()
    {
        var source = new GameSourcesTableSource(
            new FixedGameListQuery(new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10), new GameListEntryReadModel(2, "eve", "EVE Online", "EVE", 10)),
            Table(options =>
            {
                options.GameSources["eve"] = new GameSourceDescription { Source = "Swagger", SourceUrl = "https://example.org/", Taken = "Orders" };
                options.GameSources["warframe"] = new GameSourceDescription { Source = "Not open" };
            }));

        var row = Assert.Single((await BuildTableAsync(source)).Rows);

        Assert.Equal("<a href=\"/eve/\">EVE Online</a>", row.Cell("Game"));
        Assert.Equal("<a href=\"https://example.org/\">Swagger</a>", row.Cell("Source"));
        Assert.Equal("Orders", row.Cell("Taken"));
    }
}
