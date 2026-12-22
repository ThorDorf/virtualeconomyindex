using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.Hub;

/// <summary>
/// The Web host without a database: the game list is one fake game (<c>cs2</c>) and three fake tools, two of them for
/// Counter-Strike 2 registered out of order, so that the hub's order and its game filter are both exercised.
/// </summary>
public sealed class ToolsHubWebApplicationFactory : IDisposable
{
    private readonly HostingWebApplicationFactory hostingFactory = new();

    public ToolsHubWebApplicationFactory()
    {
        Factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IToolDescriptor>();
            services.AddSingleton<IGameListQuery>(new ToolsHubGameListQuery("cs2", "Counter-Strike 2"));
            services.RemoveAll<IToolDescriptor>();
            services.AddSingleton<IToolDescriptor>(new FakeToolDescriptor("cs2", "second-tool", 2));
            services.AddSingleton<IToolDescriptor>(new FakeToolDescriptor("rust", "rust-tool", 0));
            services.AddSingleton<IToolDescriptor>(new FakeToolDescriptor("cs2", "first-tool", 1));
        }));
    }

    public WebApplicationFactory<Program> Factory { get; }

    public void Dispose()
    {
        Factory.Dispose();
        hostingFactory.Dispose();
    }

    private sealed class ToolsHubGameListQuery(string slug, string name) : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GameListReadModel([new GameListEntryReadModel(7, slug, name, "CS2", 10)]));
    }
}
