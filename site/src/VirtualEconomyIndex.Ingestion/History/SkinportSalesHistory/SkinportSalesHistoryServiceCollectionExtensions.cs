using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.SkinportSalesHistory;

public static class SkinportSalesHistoryServiceCollectionExtensions
{
    public static IServiceCollection AddSkinportSalesHistoryClient(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return services.AddSourceHistoryClient<SkinportSalesHistoryClient>(configuration);
    }
}
