using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Web.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary>
/// The one Web host with <c>Database:MigrateAtStart</c> and <c>Jobs:Enabled</c> false, data protection keys in a
/// temporary folder and the given connection string (by default a closed port on the loopback address).
/// Without a database the only game is "cs2": the real cache would let every first path segment through as a possible game.
/// </summary>
public sealed class HostingWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string keysDirectory = Path.Combine(Path.GetTempPath(), "virtualeconomyindex-tests-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, string?> settings;
    private readonly bool hasDatabase;

    public HostingWebApplicationFactory(string? connectionString = null, IReadOnlyDictionary<string, string?>? additionalSettings = null)
    {
        hasDatabase = connectionString is not null;
        settings = new Dictionary<string, string?>
        {
            [DatabaseConnectionString.ConfigurationKey] = connectionString ?? BuildClosedPortConnectionString(),
            ["Database:MigrateAtStart"] = "false",
            ["Jobs:Enabled"] = "false",
            ["DataProtection:KeysDirectory"] = keysDirectory,
        };

        foreach (var setting in additionalSettings ?? new Dictionary<string, string?>())
        {
            settings[setting.Key] = setting.Value;
        }
    }

    /// <summary>A connection string whose port nothing listens on.</summary>
    public static string BuildClosedPortConnectionString()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return $"Server=127.0.0.1;Port={port};Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=development-only";
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(settings));
        if (!hasDatabase)
        {
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<IGameSlugCache, CounterStrikeOnly>()));
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(keysDirectory))
        {
            Directory.Delete(keysDirectory, recursive: true);
        }
    }

    private sealed class CounterStrikeOnly : IGameSlugCache
    {
        public bool Contains(string slug) => string.Equals(slug, "cs2", StringComparison.Ordinal);
    }
}
