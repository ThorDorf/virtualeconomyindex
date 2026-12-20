using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

public static class StatusServiceCollectionExtensions
{
    public static IServiceCollection AddOwnerStatus(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<OwnerStatusOptions>()
            .Bind(configuration.GetSection(OwnerStatusOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<OwnerKeyCookie>();
        services.AddScoped<IOwnerStatusReader, OwnerStatusReader>();
        return services;
    }
}
