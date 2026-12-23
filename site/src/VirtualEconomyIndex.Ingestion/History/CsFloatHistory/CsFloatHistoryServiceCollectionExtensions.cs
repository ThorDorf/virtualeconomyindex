using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.CsFloatHistory;

public static class CsFloatHistoryServiceCollectionExtensions
{
    public static IServiceCollection AddCsFloatHistoryClient(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return services.AddSourceHistoryClient<CsFloatHistoryClient>(configuration);
    }
}
