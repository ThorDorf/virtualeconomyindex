using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.SearchDocumentRefreshJob;

public static class SearchDocumentRefreshJobServiceCollectionExtensions
{
    public static IServiceCollection AddSearchDocumentRefreshJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSearchDocumentBuilder();
        services.AddBackgroundJob<SearchDocumentRefreshJob>();
        return services;
    }
}
