using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Features.HostingProbe;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.HostingProbe;

/// <summary>
/// The Web host with an owner key, <c>App_Data</c> in a temporary folder, two outbound addresses (one failing) and
/// <see cref="StubOutboundHandler"/> in place of the network.
/// </summary>
public sealed class HostingProbeTestHost : IDisposable
{
    public const string OwnerKey = "probe-test-owner-key-0123456789";

    public const string ReachableUrl = "https://reachable.example/zen";

    public const string FailingUrl = "https://" + StubOutboundHandler.FailingHost + "/";

    private readonly HostingWebApplicationFactory baseFactory;

    public HostingProbeTestHost(string? connectionString = null, string? ownerKey = OwnerKey, string? appDataDirectory = null)
    {
        AppDataDirectory = appDataDirectory ?? Path.Combine(Path.GetTempPath(), "virtualeconomyindex-probe-" + Guid.NewGuid().ToString("N"));
        baseFactory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
        {
            ["Owner:Key"] = ownerKey,
            ["HostingProbe:AppDataDirectory"] = AppDataDirectory,
            ["HostingProbe:OutboundUrls:0"] = ReachableUrl,
            ["HostingProbe:OutboundUrls:1"] = FailingUrl,
        });
        Factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services
                .AddHttpClient(HostingProbeServiceCollectionExtensions.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => OutboundHandler)));
    }

    public string AppDataDirectory { get; }

    public StubOutboundHandler OutboundHandler { get; } = new();

    public WebApplicationFactory<Program> Factory { get; }

    public void Dispose()
    {
        Factory.Dispose();
        baseFactory.Dispose();
        OutboundHandler.Dispose();
        if (Directory.Exists(AppDataDirectory))
        {
            Directory.Delete(AppDataDirectory, recursive: true);
        }
    }
}
