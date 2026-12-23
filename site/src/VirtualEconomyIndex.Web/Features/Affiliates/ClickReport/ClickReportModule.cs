using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Affiliates.ClickReport;

/// <summary>Registers the affiliate click report.</summary>
public sealed class ClickReportModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddAffiliateClickReport(configuration);
    }
}
