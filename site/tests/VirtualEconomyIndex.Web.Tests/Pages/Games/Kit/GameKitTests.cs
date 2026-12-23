using AngleSharp.Dom;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Games.Kit;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Kit;

public sealed class GameKitTests
{
    private const string Hub = "/sample-game/";

    private static readonly Dictionary<string, string?> Slots = new(StringComparer.Ordinal)
    {
        ["GameKits:ItemsPerSlot"] = "3",
        ["GameKits:CandidatesPerSlot"] = "4",
        ["GameKits:Games:sample-game:0:Key"] = "Weapon",
        ["GameKits:Games:sample-game:0:Kinds:0"] = "Rifle",
        ["GameKits:Games:sample-game:0:Kinds:1"] = "Pistol",
        ["GameKits:Games:sample-game:1:Key"] = "Boots",
        ["GameKits:Games:sample-game:1:Kinds:0"] = "Boots",
    };

    [Fact]
    public async Task Every_slot_runs_from_its_cheapest_item_and_the_total_is_the_cheapest_kit()
    {
        using var host = Host(
            Item("Dear rifle", "Rifle", 40m, 400m),
            Item("Good pistol", "Pistol", 10m, 300m),
            Item("Fair rifle", "Rifle", 20m, 200m),
            Item("Plain rifle", "Rifle", 30m, 100m),
            Item("Rare rifle", "Rifle", 900m, 2m),
            Item("Cheap pistol", "Pistol", 1.5m, 1m),
            Item("Old boots", "Boots", 0.25m, 9m),
            Item("New boots", "Boots", 5m, 9m));

        var page = await host.GetAsync(Hub);

        var slots = page.QuerySelectorAll(".game-kit__slot");
        Assert.Equal(["Weapon", "Boots"], slots.Select(slot => Text(slot.QuerySelector("h3")!)));
        Assert.Equal(["Cheap pistol", "Fair rifle", "Dear rifle"], slots[0].QuerySelectorAll(".game-kit__name").Select(Text));
        Assert.Equal(["1.5", "20", "40"], slots[0].QuerySelectorAll("[data-amount]").Select(item => item.GetAttribute("data-amount")!));
        Assert.Equal("$1.75", Text(page.QuerySelector(".game-kit__total")!));

        // Without the script only the cheapest item of each slot shows, and nothing that needs the script.
        Assert.Equal(["Cheap pistol", "Old boots"], page.QuerySelectorAll(".game-kit__items > li:not([hidden]) .game-kit__name").Select(Text));
        Assert.All(page.QuerySelectorAll(".game-kit__steps, .game-kit__surprise"), control => Assert.True(control.HasAttribute("hidden")));
    }

    [Fact]
    public async Task A_kit_with_an_empty_slot_is_left_out()
    {
        using var host = Host(Item("Rifle one", "Rifle", 1m, 1m), Item("Rifle two", "Rifle", 2m, 1m));

        Assert.Null((await host.GetAsync(Hub)).QuerySelector(".game-kit"));
    }

    [Fact]
    public void Every_configured_slot_has_a_name()
    {
        using var factory = new HostingWebApplicationFactory();
        var text = factory.Services.GetRequiredService<IStringLocalizer<GameKitSection>>();
        var games = factory.Services.GetRequiredService<IOptions<GameKitOptions>>().Value.Games;

        Assert.Equal(6, games["rust"].Count);
        Assert.All(games.Values.SelectMany(slots => slots), slot =>
        {
            Assert.NotEmpty(slot.Kinds);
            Assert.False(text["Slot." + slot.Key].ResourceNotFound, slot.Key);
        });
    }

    private static HubTestHost Host(params ItemKindReadModel[] items) => new(HubSamples.Hub(), settings: Slots, configureServices: services =>
    {
        services.RemoveAll<IItemKindQuery>();
        services.AddScoped<IItemKindQuery>(_ => new FixedItemKindQuery(items));
    });

    private static ItemKindReadModel Item(string name, string kind, decimal price, decimal listedValue) =>
        new(name, $"/sample-game/items/{name.Replace(' ', '-')}/", "image-key", kind, price, listedValue);

    private static string Text(IElement element) => element.TextContent.Trim();

    private sealed class FixedItemKindQuery(ItemKindReadModel[] items) : IItemKindQuery
    {
        public Task<IReadOnlyList<ItemKindReadModel>> GetAsync(string gameSlug, IReadOnlyList<string> kinds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ItemKindReadModel>>(items);
    }
}
