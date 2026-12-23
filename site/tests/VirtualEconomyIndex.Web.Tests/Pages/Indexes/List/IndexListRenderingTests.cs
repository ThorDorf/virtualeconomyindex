using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Indexes.List;

/// <summary>The index list with no index (task WEB-039).</summary>
public sealed class IndexListRenderingTests
{
    [Fact]
    public async Task With_no_index_the_page_answers_200_with_an_empty_state()
    {
        using var baseFactory = new HostingWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IIndexListQuery>();
            services.AddScoped<IIndexListQuery, NoIndexes>();
        }));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/indexes/", UriKind.Relative));
        var document = await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(document.QuerySelector("table.data-table"));
        Assert.Contains("The first index is on its way", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
    }

    private sealed class NoIndexes : IIndexListQuery
    {
        public Task<IndexListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new IndexListReadModel([]));
    }
}
