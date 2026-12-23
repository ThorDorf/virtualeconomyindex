using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

public sealed class NewsletterModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) => services.AddNewsletter(configuration);
}
