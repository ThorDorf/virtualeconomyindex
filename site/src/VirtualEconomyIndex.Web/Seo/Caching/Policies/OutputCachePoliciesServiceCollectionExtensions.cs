using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.Caching.Policies;

public static class OutputCachePoliciesServiceCollectionExtensions
{
    /// <summary>Largest response body the output cache stores (architecture section 3.3).</summary>
    public const long MaximumBodySizeBytes = 1024 * 1024;

    public static IServiceCollection AddOutputCachePolicies(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CachingOptions>()
            .Bind(configuration.GetSection(CachingOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<CachingOptions>, CachingOptionsValidator>();

        // The size limit of the cache is set by the host from Caching:OutputCacheSizeLimitMegabytes (FND-012).
        // The host already calls AddOutputCache(); this call only adds options.
        services.AddOutputCache(options => options.MaximumBodySize = MaximumBodySizeBytes);
        services
            .AddOptions<OutputCacheOptions>()
            .Configure<IOptions<CachingOptions>>((outputCacheOptions, cachingOptions) =>
            {
                foreach (var policyName in OutputCachePolicyNames.All)
                {
                    outputCacheOptions.AddPolicy(policyName, new TaggedOutputCachePolicy(cachingOptions.Value.Policies[policyName]));
                }
            });

        services.Configure<MvcOptions>(options => options.Filters.Add<CacheTagPageFilter>());
        return services;
    }
}
