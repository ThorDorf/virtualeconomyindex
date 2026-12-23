using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Accounts;

public sealed class AccountsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) => services.AddAccounts(configuration);
}
