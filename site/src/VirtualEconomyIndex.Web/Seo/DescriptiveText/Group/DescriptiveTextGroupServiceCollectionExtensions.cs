using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;

public static class DescriptiveTextGroupServiceCollectionExtensions
{
    public static IServiceCollection AddDescriptiveTextGroup(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<GroupSummaryOptions>()
            .Bind(configuration.GetSection(GroupSummaryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();

        AddFamily<GroupSizeFamily>(services);
        AddFamily<GroupRangeFamily>(services);
        AddFamily<GroupTrendFamily>(services);
        AddFamily<GroupFlatTrendFamily>(services);
        return services;
    }

    private static void AddFamily<TFamily>(IServiceCollection services)
        where TFamily : class, ISentenceFamily<GroupSummaryFacts>
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ISentenceFamily<GroupSummaryFacts>, TFamily>());
    }
}
