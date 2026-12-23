using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.ImportedHistory;

/// <summary>Registers the credits and limits of older prices that a source lets us show.</summary>
public sealed class ImportedHistoryModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<ImportedHistoryOptions>()
            .Bind(configuration.GetSection(ImportedHistoryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ImportedHistoryRules>();
    }
}
