using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Layout;

/// <summary>
/// The Web host without a database, with this assembly's test-only compiled views (<see cref="LayoutProbePage"/> and the
/// body-end probes) as an application part, and the given probe scripts added to the web root.
/// </summary>
public sealed class LayoutWebApplicationFactory : IDisposable
{
    private readonly HostingWebApplicationFactory hostingFactory = new();
    private readonly string extraWebRoot = Path.Combine(Path.GetTempPath(), "virtualeconomyindex-layout-" + Guid.NewGuid().ToString("N"));

    public LayoutWebApplicationFactory(params string[] probeScriptNames)
    {
        Directory.CreateDirectory(Path.Combine(extraWebRoot, "scripts"));
        foreach (var scriptName in probeScriptNames)
        {
            File.WriteAllText(Path.Combine(extraWebRoot, "scripts", scriptName + ".js"), "/* size-budget-bytes: 100 */\n");
        }

        Factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddRazorPages().ConfigureApplicationPartManager(manager =>
            {
                var testAssembly = typeof(LayoutProbePage).Assembly;
                if (!manager.ApplicationParts.OfType<CompiledRazorAssemblyPart>().Any(part => part.Assembly == testAssembly))
                {
                    manager.ApplicationParts.Add(new CompiledRazorAssemblyPart(testAssembly));
                }
            });
            services.AddSingleton<IStartupFilter>(new ExtraWebRootStartupFilter(extraWebRoot));
        }));
    }

    public Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> Factory { get; }

    public void Dispose()
    {
        Factory.Dispose();
        hostingFactory.Dispose();
        if (Directory.Exists(extraWebRoot))
        {
            Directory.Delete(extraWebRoot, recursive: true);
        }
    }

    /// <summary>Adds a folder to the web root before the pipeline is built, so the script registry finds the probe scripts.</summary>
    private sealed class ExtraWebRootStartupFilter(string extraWebRoot) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => application =>
        {
            var environment = application.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
            environment.WebRootFileProvider = new CompositeFileProvider(
                environment.WebRootFileProvider,
                new PhysicalFileProvider(extraWebRoot));
            next(application);
        };
    }
}
