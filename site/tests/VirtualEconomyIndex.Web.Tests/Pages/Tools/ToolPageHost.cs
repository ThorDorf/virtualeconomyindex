using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

/// <summary>The Web host without a database for the tests of the tool pages: the game list is one fake game, <c>cs2</c>.</summary>
internal sealed class ToolPageHost : IDisposable
{
    private const string Robots = "index, follow, max-image-preview:large";
    private const string ToolCacheControlPrefix = "public, max-age=60, s-maxage=300";

    private readonly HostingWebApplicationFactory hostingFactory;
    private readonly WebApplicationFactory<Program> factory;
    private readonly HttpClient client;

    public ToolPageHost(Action<IServiceCollection>? configureServices = null, IReadOnlyDictionary<string, string?>? settings = null)
    {
        hostingFactory = new HostingWebApplicationFactory(additionalSettings: settings);
        factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGameListQuery>();
            services.AddSingleton<IGameListQuery>(new FakeGameListQuery(new GameListEntryReadModel(7, "cs2", "Counter-Strike 2", "CS2", 10)));
            services.AddEmptyToolQueries();
            configureServices?.Invoke(services);
        }));
        client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
    }

    /// <summary>Reads a tool page, asserts what every public page must have, with the bare path as its canonical, and returns it.</summary>
    public async Task<IHtmlDocument> GetAsync(string path)
    {
        using var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        PublicPageAssertions.AssertPublicPage(response, html, path.Split('?')[0], Robots, ToolCacheControlPrefix);
        return new HtmlParser().ParseDocument(html);
    }

    /// <summary>The address a form request is redirected to.</summary>
    public async Task<string?> GetRedirectAsync(string path)
    {
        using var response = await client.GetAsync(path);
        return response.Headers.Location?.OriginalString;
    }

    public async Task<HttpStatusCode> GetStatusAsync(string path)
    {
        using var response = await client.GetAsync(path);
        return response.StatusCode;
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        hostingFactory.Dispose();
    }
}
