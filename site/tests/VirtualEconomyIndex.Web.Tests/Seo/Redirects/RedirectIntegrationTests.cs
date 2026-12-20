using System.Net;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Seeding;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Seo.Redirects;

/// <summary>The redirect middleware in the one Web host, against the sample-data redirect row in MySQL 8.4 (SEO-006).</summary>
[Trait("Category", "Integration")]
public sealed class RedirectIntegrationTests : IAsyncLifetime, IDisposable
{

    private const string GonePath = "/cs2/items/created-in-error/";

    private static readonly DateTime SampleNowUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private string databaseConnectionString = string.Empty;

    private HostingWebApplicationFactory? factory;

    public async Task InitializeAsync()
    {
        databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("redirect_integration_tests");
        var connectionString = databaseConnectionString;
        factory = new HostingWebApplicationFactory(
            connectionString,
            new Dictionary<string, string?> { ["Database:MigrateAtStart"] = "true" });

        // Creating the client starts the host, which applies the migrations; then the sample data set is loaded.
        using var warmUp = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SampleDataSeeder>().SeedAsync(SampleNowUtc, CancellationToken.None);

        // The sample data set has one 301 row; a 410 row is added before the first request loads the table.
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        context.Set<UrlRedirect>().Add(new UrlRedirect
        {
            CreatedAtUtc = SampleNowUtc,
            FromPath = GonePath,
            ToPath = null,
            StatusCode = 410,
            Reason = "Test: the page was created in error.",
        });
        await context.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);
    }

    public void Dispose()
    {
        factory?.Dispose();
    }

    [Fact]
    public async Task The_sample_redirect_in_upper_case_without_a_trailing_slash_gets_exactly_one_301()
    {
        using var client = factory!.CreateClient(new() { AllowAutoRedirect = false });

        using var response = await client.GetAsync("/CS2/Items/AK-47-Red-Line");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("/cs2/items/ak-47-redline/", response.Headers.GetValues("Location").Single());
    }

    [Fact]
    public async Task The_sample_redirect_keeps_the_query_string_without_page_one()
    {
        using var client = factory!.CreateClient(new() { AllowAutoRedirect = false });

        using var response = await client.GetAsync("/cs2/items/ak-47-red-line/?page=1&sort=price");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("/cs2/items/ak-47-redline/?sort=price", response.Headers.GetValues("Location").Single());
    }

    [Fact]
    public async Task A_gone_row_answers_410_not_404()
    {
        using var client = factory!.CreateClient(new() { AllowAutoRedirect = false });

        using var response = await client.GetAsync("/CS2/Items/Created-In-Error");

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.False(response.Headers.Contains("Location"));
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_path_without_a_row_is_not_redirected()
    {
        using var client = factory!.CreateClient(new() { AllowAutoRedirect = false });

        using var response = await client.GetAsync("/cs2/items/no-such-item/");

        Assert.NotEqual(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Gone, response.StatusCode);
    }
}
