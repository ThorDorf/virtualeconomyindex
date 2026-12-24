using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

/// <summary>Registers the emails about a watchlist on which something moved a lot.</summary>
public sealed class MoveEmailsModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<MoveEmailOptions>()
            .Bind(configuration.GetSection(MoveEmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddScoped<MoveEmailService>();
        services.AddBackgroundJob<MoveEmailJob>();
    }
}
