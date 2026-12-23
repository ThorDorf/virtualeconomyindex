using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Features.Advertising.Options;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Components.AdvertisingSlot;

/// <summary>
/// The Web host without a database, with the given settings and this assembly's test-only compiled views
/// (<see cref="AdvertisingSlotProbePage"/> and the layout probe page) as an application part.
/// </summary>
public sealed class AdvertisingSlotWebApplicationFactory : IDisposable
{
    private readonly HostingWebApplicationFactory hostingFactory;

    public AdvertisingSlotWebApplicationFactory(IReadOnlyDictionary<string, string?>? settings = null)
    {
        hostingFactory = new HostingWebApplicationFactory(additionalSettings: settings);
        Factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            // The one promotion of the design document, so the tests of the slot do not depend on the configured set.
            services.Replace(ServiceDescriptor.Scoped<IHousePromotionProvider, DefaultHousePromotionProvider>());

            // The markup for a network is ready before the site can load one (task MON-016); the shipped rule refuses that configuration.
            services.RemoveAll<IValidateOptions<AdvertisingOptions>>();
            services.AddRazorPages().ConfigureApplicationPartManager(manager =>
            {
                var testAssembly = typeof(AdvertisingSlotProbePage).Assembly;
                if (!manager.ApplicationParts.OfType<CompiledRazorAssemblyPart>().Any(part => part.Assembly == testAssembly))
                {
                    manager.ApplicationParts.Add(new CompiledRazorAssemblyPart(testAssembly));
                }
            });
        }));
    }

    public WebApplicationFactory<Program> Factory { get; }

    public async Task<string> GetStringAsync(string path, string? cookie = null)
    {
        using var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public void Dispose()
    {
        Factory.Dispose();
        hostingFactory.Dispose();
    }
}
