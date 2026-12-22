using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

/// <summary>
/// The Web host with <c>StyleGuide:Enabled</c> true and no database (migration and jobs off, a closed database port).
/// With <c>includeProbeExamples</c> the test-only compiled example <c>_Probe.cshtml</c> is added as an
/// application part; it exists only in tests that ask for it.
/// </summary>
public sealed class StyleGuideApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string keysDirectory = Path.Combine(Path.GetTempPath(), "virtualeconomyindex-styleguide-" + Guid.NewGuid().ToString("N"));
    private readonly bool enabled;
    private readonly bool includeProbeExamples;

    public StyleGuideApplicationFactory(bool enabled = true, bool includeProbeExamples = false)
    {
        this.enabled = enabled;
        this.includeProbeExamples = includeProbeExamples;
    }

    /// <summary>True for the ordinary style guide: enabled, without the probe example.</summary>
    internal bool HasDefaultSettings => enabled && !includeProbeExamples;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["StyleGuide:Enabled"] = enabled ? "true" : "false",
            [DatabaseConnectionString.ConfigurationKey] = HostingWebApplicationFactory.BuildClosedPortConnectionString(),
            ["Database:MigrateAtStart"] = "false",
            ["Jobs:Enabled"] = "false",
            ["DataProtection:KeysDirectory"] = keysDirectory,
        }));

        if (includeProbeExamples)
        {
            builder.ConfigureServices(services => services.AddRazorPages().ConfigureApplicationPartManager(manager =>
            {
                var testAssembly = typeof(StyleGuideProbeExample).Assembly;
                if (!manager.ApplicationParts.OfType<CompiledRazorAssemblyPart>().Any(part => part.Assembly == testAssembly))
                {
                    manager.ApplicationParts.Add(new CompiledRazorAssemblyPart(testAssembly));
                }
            }));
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
}
