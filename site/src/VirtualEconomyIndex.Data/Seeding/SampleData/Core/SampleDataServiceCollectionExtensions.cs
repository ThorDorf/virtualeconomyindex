using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Data.Seeding;

public static class SampleDataServiceCollectionExtensions
{
    /// <summary>
    /// Registers the seeder, the <c>--seed-sample-data</c> command and every <see cref="ISampleDataPart"/> found in the
    /// Data assembly (all scoped, because they use the scoped database context), plus <see cref="ISlugAllocator"/> and
    /// <see cref="TimeProvider.System"/> when absent. Safe to call many times.
    /// </summary>
    public static IServiceCollection AddSampleData(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSlugAllocator();
        services.TryAddScoped<SampleDataSeeder>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IHostCommand, SeedSampleDataHostCommand>());

        var partTypes = typeof(AssemblyMarker).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(ISampleDataPart).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);
        foreach (var partType in partTypes)
        {
            services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(ISampleDataPart), partType));
        }

        return services;
    }
}
