using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Tests.Layout;

namespace VirtualEconomyIndex.Web.Tests.Components.GamesMenu;

public sealed class GamesMenuOptionsTests
{
    [Fact]
    public void Every_game_of_the_menu_has_a_drawing_that_exists()
    {
        using var layout = new LayoutWebApplicationFactory();
        var environment = layout.Factory.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        var games = layout.Factory.Services.GetRequiredService<IOptions<GamesMenuOptions>>().Value.Games;

        Assert.NotEmpty(games);
        Assert.All(games.Values, game => Assert.True(environment.WebRootFileProvider.GetFileInfo(game.Url).Exists, game.Url));
    }
}
