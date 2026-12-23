using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

/// <summary>The shipped lists are complete: a missing text would show its key on the page.</summary>
public sealed class ItemPriceListConfigurationTests
{
    private static readonly string[] RequiredTexts = ["LinkText", "Choice", "Action", "Heading", "Introduction", "PageTitle", "PageDescription"];

    [Fact]
    public void Every_game_has_a_window_for_the_long_change()
    {
        using var factory = new HostingWebApplicationFactory();
        var games = factory.Services.GetRequiredService<IOptions<ItemPriceListOptions>>().Value.Games;

        Assert.All(games, game => Assert.InRange(game.Value.ChangeWindowDays, 31, 365));
    }

    [Theory]
    [InlineData("osrs", "most-traded", "prayer-training", "herblore-training", "construction-training", "crafting-training", "runes", "raid-gear", "herblore-supplies")]
    [InlineData("rs3", "most-traded", "rares", "boss-gear", "prayer-training", "herblore-training", "construction-training", "summoning-training", "herblore-supplies", "runes")]
    public void Every_list_has_its_texts_and_no_item_twice(string gameSlug, params string[] listSlugs)
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var text = scope.ServiceProvider.GetRequiredService<IStringLocalizer<ItemPriceListModel>>();
        var lists = scope.ServiceProvider.GetRequiredService<IOptions<ItemPriceListOptions>>().Value.Games[gameSlug].Lists;

        Assert.Equal(listSlugs, lists.OrderBy(list => list.Value.SortOrder).Select(list => list.Key));
        foreach (var (slug, list) in lists)
        {
            Assert.All(
                RequiredTexts,
                key => Assert.NotEqual(slug + "." + key, text.ForGame(slug + "." + key, gameSlug)));
            Assert.InRange(text.ForGame(slug + ".PageDescription", gameSlug).Length, 120, 155);
            Assert.Equal(gameSlug == "rs3", text.ForGame(slug + ".Heading", gameSlug).EndsWith("RuneScape 3", StringComparison.Ordinal));
            Assert.Equal(list.Items.Count, list.Items.Select(item => item.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }

        Assert.All(lists["prayer-training"].Items, item => Assert.True(item.Experience > 0m, item.Name));

        foreach (var (slug, list) in lists.Where(list => list.Value.Methods.Values.Any(method => method.Recipes.Count > 0)))
        {
            Assert.All([".MethodsTableHeading", ".MethodsTableText", ".TableHeading", ".Note"], suffix => Assert.NotEqual(slug + suffix, text.ForGame(slug + suffix, gameSlug, 1m, "13,034,431")));
            Assert.All(list.Methods, method =>
            {
                Assert.NotEqual(slug + ".Method." + method.Key, text.ForGame(slug + ".Method." + method.Key, gameSlug));
                Assert.NotEqual(slug + ".Method." + method.Key + ".Text", text.ForGame(slug + ".Method." + method.Key + ".Text", gameSlug));
                Assert.StartsWith(gameSlug == "rs3" ? "https://runescape.wiki/w/" : "https://oldschool.runescape.wiki/w/", method.Value.SourceUrl, StringComparison.Ordinal);
            });
            Assert.All(list.Methods.Values.SelectMany(method => method.Recipes), recipe =>
            {
                Assert.InRange(recipe.RequiredLevel, 1, 110);
                Assert.True(recipe.Experience > 0m, recipe.Title);
                Assert.NotEmpty(recipe.Title);
                Assert.NotEmpty(recipe.Materials);
                Assert.All(recipe.Materials, material => Assert.True(material.Quantity > 0m, recipe.Title));
                Assert.True(recipe.Product is null or { Quantity: > 0m, Name.Length: > 0 }, recipe.Title);
            });
        }

        if (gameSlug == "rs3")
        {
            // The ways to train Prayer compared so far belong to Old School RuneScape.
            Assert.Empty(lists["prayer-training"].Methods);
            return;
        }

        var methods = lists["prayer-training"].Methods;
        Assert.Equal(["gilded-altar", "bone-shards", "chaos-altar", "ensouled-heads"], methods.OrderBy(method => method.Value.SortOrder).Select(method => method.Key));
        foreach (var (key, method) in methods)
        {
            Assert.All(["", ".Text"], suffix => Assert.False(text["prayer-training.Method." + key + suffix].ResourceNotFound, key + suffix));
            Assert.Equal(key == "ensouled-heads", text["prayer-training.Method." + key + ".Column"].ResourceNotFound);
            Assert.StartsWith("https://oldschool.runescape.wiki/w/", method.SourceUrl, StringComparison.Ordinal);
            var names = method.Groups.SelectMany(group => group.Items).ToList();
            Assert.Equal(names.Count, names.Select(item => item.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(names, item => Assert.True(item.Experience > 0m, item.Name));
            Assert.All(method.Groups.SelectMany(group => group.Materials), material => Assert.True(material.Quantity > 0, material.Name));
        }

        // The shards are made of the bones of the list.
        Assert.Subset(lists["prayer-training"].Items.Select(item => item.Name).ToHashSet(), methods["bone-shards"].Groups[0].Items.Select(item => item.Name).ToHashSet());
        Assert.True(lists["prayer-training"].Contains("Ensouled dragon head"));
        Assert.False(lists["prayer-training"].Contains("Nature rune"));
    }
}
