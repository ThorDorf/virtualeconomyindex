using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Games.PatienceBoard;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.PatienceBoard;

public sealed class PatienceBoardTests
{
    [Fact]
    public async Task The_largest_share_comes_first_and_the_sentence_starts_with_the_configured_item()
    {
        var model = await BuildAsync(HubSamples.GameSlug, Price("Cookie", 1000m, 950m), Price("Book", 100m, 80m), Price("Block", 10m, 9m));

        Assert.NotNull(model);
        Assert.Equal(["Book", "Block", "Cookie"], model.Items.Select(item => item.Name));
        Assert.Equal([100, 50, 25], model.Items.Select(item => item.BarWidth));
        Assert.Equal("Cookie", model.First.Name);
        Assert.Contains("50", model.First.SavingText, StringComparison.Ordinal);
        Assert.StartsWith("5", model.First.ShareText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Too_few_prices_or_a_game_without_a_board_show_none()
    {
        Assert.Null(await BuildAsync(HubSamples.GameSlug, Price("Cookie", 1000m, 950m)));
        Assert.Null(await BuildAsync("other-game", Price("Cookie", 1000m, 950m), Price("Book", 100m, 80m), Price("Block", 10m, 9m)));
    }

    [Fact]
    public void The_shipped_board_names_listed_items()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.Game.HypixelSkyBlock.json"))
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.Game.HypixelSkyBlock.json"))
            .Build();

        var board = configuration.GetSection(PatienceBoardOptions.SectionName).Get<PatienceBoardOptions>()!.Games["hypixel-skyblock"];
        var listed = configuration.GetSection("CatalogueImport:HypixelSkyBlock:Items").GetChildren().Select(item => item["Name"]).ToHashSet();
        Assert.Contains(board.FirstItem, board.Items);
        Assert.All(board.Items, name => Assert.Contains(name, listed));
    }

    private static async Task<PatienceBoardModel?> BuildAsync(string configuredGame, params BuyOrderPriceReadModel[] prices)
    {
        var options = new PatienceBoardOptions { MinimumItemCount = 3 };
        options.Games[configuredGame] = new PatienceBoardGame { FirstItem = "Cookie", Items = [.. prices.Select(price => price.Name)] };
        var section = new PatienceBoardSection(new FixedPrices(prices), Options.Create(options), DisplayFormatterFactory.Create(), new FakeItemPictureColour());
        return (PatienceBoardModel?)await section.BuildModelAsync(new GameHubContext(HubSamples.Hub()), CancellationToken.None);
    }

    private static BuyOrderPriceReadModel Price(string name, decimal now, decimal order) => new(name, $"/sample-game/items/{name}/", now, order);

    private sealed class FixedPrices(IReadOnlyList<BuyOrderPriceReadModel> prices) : IBuyOrderPricesQuery
    {
        public Task<IReadOnlyList<BuyOrderPriceReadModel>> GetAsync(string gameSlug, IReadOnlyCollection<string> itemNames, CancellationToken cancellationToken) => Task.FromResult(prices);
    }
}
