using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Seo.IndexStates;

/// <summary>The index-state filter in the one Web host, on the test-only pages of <see cref="IndexStatesTestEndpointModule"/>.</summary>
[Trait("Category", "Integration")]
public sealed class IndexStatesIntegrationTests
{
    [Theory]
    [InlineData(IndexStatesTestEndpointModule.HiddenPath, HttpStatusCode.NotFound)]
    [InlineData(IndexStatesTestEndpointModule.NoIndexPath, HttpStatusCode.OK)]
    [InlineData(IndexStatesTestEndpointModule.IndexablePath, HttpStatusCode.OK)]
    public async Task The_index_state_decides_the_status(string path, HttpStatusCode expected)
    {
        using var factory = new HostingWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public void The_filter_is_registered_once()
    {
        using var factory = new HostingWebApplicationFactory();

        var options = factory.Services.GetRequiredService<IOptions<MvcOptions>>().Value;

        var registrations = options.Filters.OfType<TypeFilterAttribute>().Count(filter => filter.ImplementationType == typeof(IndexStatePageFilter));
        Assert.Equal(1, registrations);
    }

    [Fact(Skip = "No item page exists yet; the test-only pages above cover Hidden (404) and NoIndex (200) until the item page task provides one.")]
    public Task A_sample_data_item_page_follows_its_stored_state() => Task.CompletedTask;
}
