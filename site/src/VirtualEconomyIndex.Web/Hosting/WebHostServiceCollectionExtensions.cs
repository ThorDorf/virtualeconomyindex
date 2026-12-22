using System.Globalization;
using IPNetwork = System.Net.IPNetwork;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>The framework services of the one Web host (architecture sections 3.1, 3.3, 3.7 and 3.8).</summary>
public static class WebHostServiceCollectionExtensions
{
    /// <summary>The one culture of the site: numbers and dates are formatted with <c>en-US</c> (decision TECH-12).</summary>
    public const string CultureName = "en-US";

    /// <summary>Folder of the localisation resource files (architecture section 3.7).</summary>
    public const string ResourcesPath = "Resources";

    private const int BytesPerMegabyte = 1024 * 1024;

    /// <summary>
    /// Registers Razor Pages, lowercase URLs with a trailing slash, localisation with the fixed culture
    /// <see cref="CultureName"/> and no request culture providers, the output cache, the rate limiter shell (policies come
    /// from FND-014), authentication, authorisation, anti-forgery, <c>HybridCache</c>, problem details, data protection
    /// keys in <c>DataProtection:KeysDirectory</c>, forwarded headers trusted only from <c>ForwardedHeaders:KnownNetworks</c>,
    /// the <c>/health</c> probe and <see cref="HostPipelineStartupFilter"/>.
    /// </summary>
    public static WebApplicationBuilder AddWebHostServices(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var services = builder.Services;
        var configuration = builder.Configuration;

        services.AddRazorPages();
        services.Configure<RouteOptions>(options =>
        {
            options.LowercaseUrls = true;
            options.AppendTrailingSlash = true;
        });

        services.AddLocalization(options => options.ResourcesPath = ResourcesPath);
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var culture = CultureInfo.GetCultureInfo(CultureName);
            options.DefaultRequestCulture = new RequestCulture(culture);
            options.SupportedCultures = [culture];
            options.SupportedUICultures = [culture];
            options.RequestCultureProviders.Clear();
        });

        services
            .AddOptions<OutputCacheHostOptions>()
            .Bind(configuration.GetSection(OutputCacheHostOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOutputCache();
        services
            .AddOptions<OutputCacheOptions>()
            .Configure<IOptions<OutputCacheHostOptions>>((options, hostOptions) =>
                options.SizeLimit = (long)hostOptions.Value.OutputCacheSizeLimitMegabytes * BytesPerMegabyte);

        services.AddRateLimiter(_ => { });
        services.AddAuthentication();
        services.AddAuthorization();
        services.AddAntiforgery();
        services.AddHybridCache();
        services.AddProblemDetails();

        services
            .AddOptions<DataProtectionHostOptions>()
            .Bind(configuration.GetSection(DataProtectionHostOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddDataProtection();
        services.RemoveDataProtectionRegistryPolicy();
        WindowsRegistryAvoidance.UseDirectConnectionsOnWindows();
        services
            .AddOptions<KeyManagementOptions>()
            .Configure<IOptions<DataProtectionHostOptions>, IHostEnvironment, ILoggerFactory>((options, hostOptions, environment, loggerFactory) =>
            {
                var keysDirectory = Path.GetFullPath(hostOptions.Value.KeysDirectory, environment.ContentRootPath);
                options.XmlRepository = new FileSystemXmlRepository(new DirectoryInfo(keysDirectory), loggerFactory);
            });

        services
            .AddOptions<ForwardedHeadersHostOptions>()
            .Bind(configuration.GetSection(ForwardedHeadersHostOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.KnownNetworks.All(network => IPNetwork.TryParse(network, out _)), "ForwardedHeaders:KnownNetworks holds a value that is not a network in CIDR notation.")
            .ValidateOnStart();
        services
            .AddOptions<ForwardedHeadersOptions>()
            .Configure<IOptions<ForwardedHeadersHostOptions>>((options, hostOptions) =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = 1;
                options.KnownProxies.Clear();
                options.KnownIPNetworks.Clear();
                foreach (var network in hostOptions.Value.KnownNetworks)
                {
                    options.KnownIPNetworks.Add(IPNetwork.Parse(network));
                }
            });

        services.AddSingleton<DatabaseHealthProbe>();
        services.AddTransient<IStartupFilter, HostPipelineStartupFilter>();

        return builder;
    }
}
