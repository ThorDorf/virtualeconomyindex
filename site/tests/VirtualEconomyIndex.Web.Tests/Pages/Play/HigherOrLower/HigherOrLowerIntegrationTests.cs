using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.HigherOrLower;

/// <summary><c>/play/higher-or-lower/</c> against the sample database, whose items get a picture key first.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HigherOrLowerIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string PagePath = "/play/higher-or-lower/";

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync("UPDATE items SET image_source_url = CONCAT('key-', slug)");
    }

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task The_daily_round_starts_and_goes_on_with_prices_from_the_database()
    {
        using var baseFactory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc)))));
        using var client = factory.CreateClient();

        using var start = await client.GetAsync(new Uri(PagePath, UriKind.Relative));
        var startHtml = await start.Content.ReadAsStringAsync();
        PublicPageAssertions.AssertPublicPage(start, startHtml, PagePath, "index, follow, max-image-preview:large", "public");
        Assert.Contains("name=\"round\" value=\"2026-12-31\"", startHtml, StringComparison.Ordinal);

        Assert.Contains($"href=\"{PagePath}\"", startHtml[startHtml.IndexOf("<footer", StringComparison.Ordinal)..], StringComparison.Ordinal);

        using var next = await client.GetAsync(new Uri(PagePath + "?round=2026-12-31&answers=h", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        Assert.Contains("Question 2 of 10", await next.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }
}
