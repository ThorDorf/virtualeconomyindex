using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Tests.Layout;

namespace VirtualEconomyIndex.Web.Tests.Components.GamesMenu;

public sealed class GamesMenuOptionsTests
{
    [Fact]
    public void Every_game_of_the_menu_has_a_picture_and_its_drawing_exists()
    {
        using var layout = new LayoutWebApplicationFactory();
        var environment = layout.Factory.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        var games = layout.Factory.Services.GetRequiredService<IOptions<GamesMenuOptions>>().Value.Games;

        Assert.NotEmpty(games);
        var pictures = layout.Factory.Services.GetRequiredService<IItemImageUrlProvider>();
        Assert.All(games.Values, game =>
        {
            var address = pictures.GetUrl(game.ImageKey, 256);
            Assert.NotNull(address);
            Assert.True(!ItemDrawing.IsDrawing(game.ImageKey) || environment.WebRootFileProvider.GetFileInfo(address).Exists, address);
        });
    }
}
