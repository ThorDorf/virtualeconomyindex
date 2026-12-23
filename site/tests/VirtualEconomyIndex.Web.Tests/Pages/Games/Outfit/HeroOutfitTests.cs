using AngleSharp.Dom;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Outfit;

public sealed class HeroOutfitTests
{
    private const string Hub = "/sample-game/";

    [Fact]
    public async Task Every_hero_has_one_set_and_the_first_is_chosen()
    {
        using var host = Host(
            new("Sand King", "Tunnel Raider", [Part("Arms", 4.5m), Part("Back", 1.25m)], Part("Tunnel Raider", 5m)),
            new("Sand King", "Cheaper set", [Part("Legs", 1m), Part("Head", 1m)], null),
            new("Lifestealer", "Obsidian Atrocity", [Part("Belt", 0.5m), Part("Claws", 0.5m)], null));

        var page = await host.GetAsync(Hub);

        Assert.Equal(["Sand King", "Lifestealer"], page.QuerySelectorAll(".hero-outfits__hero").Select(Text));
        Assert.Equal(["Tunnel Raider", "Obsidian Atrocity"], page.QuerySelectorAll(".hero-outfits__set").Select(Text));
        Assert.Equal(["$5.75", "$1.00"], page.QuerySelectorAll(".hero-outfits__total").Select(Text));
        Assert.Equal("$4.50 at Skinport", Text(page.QuerySelector(".hero-outfits__offer")!));
        Assert.Equal("Sold as one set: $5.00 at Skinport", Text(Assert.Single(page.QuerySelectorAll(".hero-outfits__whole"))));
        Assert.Equal([true, false], page.QuerySelectorAll(".hero-outfits__input").Select(input => input.HasAttribute("checked")));
    }

    [Fact]
    public async Task Without_a_complete_set_the_section_is_left_out()
    {
        using var host = Host();

        Assert.Null((await host.GetAsync(Hub)).QuerySelector(".hero-outfits"));
    }

    private static HubTestHost Host(params HeroOutfitReadModel[] outfits) => new(HubSamples.Hub(), configureServices: services =>
    {
        services.RemoveAll<IHeroOutfitQuery>();
        services.AddScoped<IHeroOutfitQuery>(_ => new FixedOutfitQuery(outfits));
    });

    private static HeroOutfitPartReadModel Part(string name, decimal price) => new(name, $"/sample-game/items/{name.Replace(' ', '-')}/", "image-key", price, "Skinport");

    private static string Text(IElement element) => element.TextContent.Trim();

    private sealed class FixedOutfitQuery(HeroOutfitReadModel[] outfits) : IHeroOutfitQuery
    {
        public Task<IReadOnlyList<HeroOutfitReadModel>> GetAsync(string gameSlug, int minimumParts, decimal maximumTotalToWholeSet, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HeroOutfitReadModel>>(outfits);
    }
}
