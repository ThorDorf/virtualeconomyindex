using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Seo.IndexStates;

public static class IndexStatesServiceCollectionExtensions
{
    public static IServiceCollection AddIndexStates(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IPageIndexStateResolver, PageIndexStateResolver>();
        services.Configure<MvcOptions>(options => options.Filters.Add<IndexStatePageFilter>());
        return services;
    }
}
