using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

public static class RetentionDeleterServiceCollectionExtensions
{
    public static IServiceCollection AddRetentionDeleter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IRetentionDeleter, RetentionDeleter>();
        return services;
    }
}
