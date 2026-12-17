namespace VirtualEconomyIndex.Web.Features.HostingProbe;

public static class HostingProbeServiceCollectionExtensions
{
    /// <summary>The name of the <see cref="HttpClient"/> used for the outbound HTTPS lines.</summary>
    public const string HttpClientName = "HostingProbe";

    public static IServiceCollection AddHostingProbe(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<HostingProbeOptions>()
            .Bind(configuration.GetSection(HostingProbeOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.OutboundUrls.All(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps),
                "HostingProbe:OutboundUrls holds a value that is not an absolute HTTPS address.")
            .ValidateOnStart();

        services.AddHttpClient(HttpClientName);
        services.AddScoped<HostingProbeReport>();
        return services;
    }
}
