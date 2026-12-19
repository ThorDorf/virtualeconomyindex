using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Web.Seo.Redirects;

namespace VirtualEconomyIndex.Web.Tests.Seo.Redirects;

internal static class RedirectTableFactory
{
    /// <summary>Builds a table whose scopes resolve <paramref name="query"/>; the lifetime of the table is the test.</summary>
    public static RedirectTable Create(
        FakeRedirectsQuery query,
        FakeTimeProvider timeProvider,
        CapturingLogger<RedirectTable>? logger = null,
        RedirectsOptions? redirectsOptions = null)
    {
        var services = new ServiceCollection();
        services.AddScoped<IRedirectsQuery>(_ => query);
        var provider = services.BuildServiceProvider();

        return new RedirectTable(
            provider.GetRequiredService<IServiceScopeFactory>(),
            timeProvider,
            Options.Create(redirectsOptions ?? new RedirectsOptions()),
            logger ?? new CapturingLogger<RedirectTable>());
    }
}
