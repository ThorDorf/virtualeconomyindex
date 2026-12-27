using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>Invites those who build something to the free data interface, with the answer for the item on the stage of the first game.</summary>
public sealed class HomeFreeDataSection(GameFaces gameFaces, IOptions<ApiKeyOptions> keyOptions, IConfiguration configuration) : IPageSection<HomePageContext>
{
    public int Order => 600;

    public string PartialPath => "~/Pages/Company/FreeData/_HomeFreeData.cshtml";

    public async ValueTask<object?> BuildModelAsync(HomePageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!configuration.GetValue<bool>(ApiOptions.EnabledKey) || !configuration.GetValue<bool>(AccountsOptions.FeatureKey))
        {
            return null;
        }

        var faces = await gameFaces.GetAsync(cancellationToken);
        return context.Games.Select(game => faces.GetValueOrDefault(game.Slug)?.Showpiece).FirstOrDefault(item => item is not null) is { } item
            ? new HomeFreeData(
                keyOptions.Value.RequestsPerDay.ToString("N0", CultureInfo.InvariantCulture),
                $"{ApiRouteGroups.VersionOnePrefix}/games/{item.GameSlug}/items/{item.ItemSlug}",
                item.ItemName,
                item.Price.ToString("0.####", CultureInfo.InvariantCulture))
            : null;
    }
}
