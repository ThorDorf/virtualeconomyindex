using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

/// <summary>
/// The Web host without a database, with this assembly's test-only compiled views (<see cref="PageSectionsProbePage"/> and
/// its section partials) as an application part and the three fake sections of <see cref="ProbePageContext"/> registered
/// the way a section task registers its class: as <see cref="IPageSection{TContext}"/>, in no particular order.
/// </summary>
public sealed class PageSupportWebApplicationFactory : IDisposable
{
    private readonly HostingWebApplicationFactory hostingFactory = new();

    public PageSupportWebApplicationFactory()
    {
        Factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddRazorPages().ConfigureApplicationPartManager(manager =>
            {
                var testAssembly = typeof(PageSectionsProbePage).Assembly;
                if (!manager.ApplicationParts.OfType<CompiledRazorAssemblyPart>().Any(part => part.Assembly == testAssembly))
                {
                    manager.ApplicationParts.Add(new CompiledRazorAssemblyPart(testAssembly));
                }
            });
            services.AddScoped<IPageSection<ProbePageContext>, LateProbeSection>();
            services.AddScoped<IPageSection<ProbePageContext>, BrokenProbeSection>();
            services.AddScoped<IPageSection<ProbePageContext>, EarlyProbeSection>();
        }));
    }

    public WebApplicationFactory<Program> Factory { get; }

    public void Dispose()
    {
        Factory.Dispose();
        hostingFactory.Dispose();
    }
}
