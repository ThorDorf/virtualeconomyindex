using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

public static class CaseServiceCollectionExtensions
{
    /// <summary>Registers the case page's options, context factory and body builder (task WEB-027).</summary>
    public static IServiceCollection AddContainersCase(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<CasePageOptions>()
            .Bind(configuration.GetSection(CasePageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddScoped<CasePageContextFactory>();
        services.TryAddScoped<CasePageBodyBuilder>();
        return services;
    }
}
