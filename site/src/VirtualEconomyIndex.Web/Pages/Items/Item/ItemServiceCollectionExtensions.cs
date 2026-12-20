using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

public static class ItemServiceCollectionExtensions
{
    /// <summary>Registers the item page's options, context factory and body builder (task WEB-020).</summary>
    public static IServiceCollection AddItemsItem(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<ItemPageOptions>()
            .Bind(configuration.GetSection(ItemPageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddLocalization();
        services.TryAddScoped<ItemPageContextFactory>();
        services.TryAddScoped<ItemPageBodyBuilder>();
        return services;
    }
}
