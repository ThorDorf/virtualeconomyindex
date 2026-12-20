using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Web.Seo.Routing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.ItemSuggestions;

/// <summary>The Web host without a database: one game (<c>cs2</c>), a fake search query and a fake item page query.</summary>
internal sealed class ToolItemSuggestionsApplicationFactory(FakeSearchQuery searchQuery, FakeItemPageQuery itemPageQuery)
    : WebApplicationFactory<Program>
{
    public const string GameSlug = "cs2";

    private readonly string keysDirectory = Path.Combine(Path.GetTempPath(), "virtualeconomyindex-suggestions-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [DatabaseConnectionString.ConfigurationKey] = HostingWebApplicationFactory.BuildClosedPortConnectionString(),
            ["Database:MigrateAtStart"] = "false",
            ["Jobs:Enabled"] = "false",
            ["DataProtection:KeysDirectory"] = keysDirectory,
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IGameSlugCache>();
            services.AddSingleton<IGameSlugCache>(new FakeGameSlugCache());
            services.RemoveAll<ISearchQuery>();
            services.AddSingleton<ISearchQuery>(searchQuery);
            services.RemoveAll<IItemPageQuery>();
            services.AddSingleton<IItemPageQuery>(itemPageQuery);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(keysDirectory))
        {
            Directory.Delete(keysDirectory, recursive: true);
        }
    }

    private sealed class FakeGameSlugCache : IGameSlugCache
    {
        public bool Contains(string slug) => slug == GameSlug;
    }
}
