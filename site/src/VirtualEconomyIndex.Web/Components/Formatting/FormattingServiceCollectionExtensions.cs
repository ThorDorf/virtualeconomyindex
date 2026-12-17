namespace VirtualEconomyIndex.Web.Components.Formatting;

public static class FormattingServiceCollectionExtensions
{
    public static IServiceCollection AddFormatting(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IDisplayFormatter, DisplayFormatter>();
        return services;
    }
}
