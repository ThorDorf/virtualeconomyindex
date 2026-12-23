using VirtualEconomyIndex.Data.Composition.Commands;

namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

public static class ClickReportServiceCollectionExtensions
{
    /// <summary>Registers the click report, its command and the monthly click summary.</summary>
    public static IServiceCollection AddAffiliateClickReport(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<AffiliateClickReportOptions>()
            .Bind(configuration.GetSection(AffiliateClickReportOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<AffiliateClickReportQuery>();
        services.AddScoped<AffiliateClickSummary>();
        services.AddScoped<IHostCommand, AffiliateClickReportCommand>();
        return services;
    }
}
