using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

public sealed class AdvertisingOptionsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<AdvertisingOptions>().Bind(configuration.GetSection(AdvertisingOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<AdvertisingOptions>, AdvertisingOptionsValidator>();
    }
}
