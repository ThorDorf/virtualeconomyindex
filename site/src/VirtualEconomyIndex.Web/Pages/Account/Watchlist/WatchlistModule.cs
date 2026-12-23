using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>Registers the watchlist that works without an account.</summary>
public sealed class WatchlistModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddWatchlistPage(configuration);
    }
}
