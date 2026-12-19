using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Operations;

public static class LinkGraphProblemsQueryServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ILinkGraphProblemsQuery"/> (scoped), its <c>LinkGraph</c> thresholds and the query infrastructure.</summary>
    public static IServiceCollection AddLinkGraphProblemsQuery(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddQueryInfrastructure(configuration);
        services
            .AddOptions<LinkGraphProblemsOptions>()
            .Bind(configuration.GetSection(LinkGraphProblemsOptions.SectionName))
            .Validate(
                options => options.MinimumInboundLinks >= 0 && options.MaximumClickDepth >= 0,
                "LinkGraph:MinimumInboundLinks and LinkGraph:MaximumClickDepth must not be negative.");
        services.TryAddScoped<ILinkGraphProblemsQuery, LinkGraphProblemsQuery>();
        return services;
    }
}
