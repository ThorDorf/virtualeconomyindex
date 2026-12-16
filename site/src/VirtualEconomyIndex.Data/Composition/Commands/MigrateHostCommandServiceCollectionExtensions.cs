using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace VirtualEconomyIndex.Data.Composition.Commands;

public static class MigrateHostCommandServiceCollectionExtensions
{
    public static IServiceCollection AddMigrateHostCommand(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<IHostCommand, MigrateHostCommand>();
        return services;
    }
}
