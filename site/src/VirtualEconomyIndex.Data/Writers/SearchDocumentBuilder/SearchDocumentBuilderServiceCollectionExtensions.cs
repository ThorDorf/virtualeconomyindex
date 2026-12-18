using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

#pragma warning disable IDE0130 // Namespace is the project plus the area folder only (task convention 1).
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

public static class SearchDocumentBuilderServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ISearchDocumentBuilder"/> as a scoped service. It needs the
    /// <c>VirtualEconomyIndexDbContext</c> that <c>AddDatabase</c> registers.
    /// </summary>
    public static IServiceCollection AddSearchDocumentBuilder(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ISearchDocumentBuilder, SearchDocumentBuilder>();
        return services;
    }
}
