using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.GameSwitcher;

namespace VirtualEconomyIndex.Web.Tests.Components.GameSwitcher;

public sealed class GameSwitcherViewComponentTests
{
    private static readonly IReadOnlyList<GameSwitcherEntry> Games =
    [
        new("cs2", "Counter-Strike 2"),
        new("rust", "Rust"),
    ];

    [Fact]
    public void Rejects_a_missing_list_of_games()
    {
        Assert.Throws<ArgumentNullException>(() => CreateComponent().Invoke(null!));
    }

    [Theory]
    [InlineData(null, "Name")]
    [InlineData("", "Name")]
    [InlineData("cs2", null)]
    [InlineData("cs2", " ")]
    public void Rejects_an_entry_without_slug_or_name(string? slug, string? name)
    {
        var games = new List<GameSwitcherEntry> { new(slug!, name!) };

        Assert.ThrowsAny<ArgumentException>(() => CreateComponent().Invoke(games));
    }

    [Fact]
    public void Without_a_current_game_the_summary_is_all_games_and_the_root_item_is_current()
    {
        var model = BuildModel(CreateComponent().Invoke(Games));

        Assert.Equal("All games", model.SummaryLabel);
        Assert.Equal(["All games", "Counter-Strike 2", "Rust"], model.Items.Select(item => item.Label));
        Assert.Equal(["/", "/cs2/", "/rust/"], model.Items.Select(item => item.Url));
        Assert.Equal([true, false, false], model.Items.Select(item => item.IsCurrent));
    }

    [Fact]
    public void With_a_current_game_the_summary_is_its_name_and_only_its_item_is_current()
    {
        var model = BuildModel(CreateComponent().Invoke(Games, currentGame: "rust"));

        Assert.Equal("Rust", model.SummaryLabel);
        Assert.Equal([false, false, true], model.Items.Select(item => item.IsCurrent));
    }

    [Fact]
    public void A_current_game_that_is_not_listed_is_treated_as_no_game()
    {
        var model = BuildModel(CreateComponent().Invoke(Games, currentGame: "unknown"));

        Assert.Equal("All games", model.SummaryLabel);
        Assert.Equal([true, false, false], model.Items.Select(item => item.IsCurrent));
    }

    [Fact]
    public void A_blank_current_game_is_treated_as_no_game()
    {
        var model = BuildModel(CreateComponent().Invoke(Games, currentGame: "  "));

        Assert.Equal("All games", model.SummaryLabel);
    }

    [Fact]
    public void With_no_games_only_the_all_games_item_is_listed()
    {
        var model = BuildModel(CreateComponent().Invoke([]));

        Assert.Equal("All games", model.SummaryLabel);
        Assert.Single(model.Items);
    }

    private static GameSwitcherViewComponent CreateComponent() => new(new FakeLocalizer());

    private static GameSwitcherViewModel BuildModel(IViewComponentResult result)
    {
        var viewResult = Assert.IsType<ViewViewComponentResult>(result);
        return Assert.IsType<GameSwitcherViewModel>(viewResult.ViewData?.Model);
    }

    private sealed class FakeLocalizer : IStringLocalizer<GameSwitcherViewComponent>
    {
        public LocalizedString this[string name] => new(name, name == "AllGames" ? "All games" : name);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
