using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Ingestion.SteamInventory;
using VirtualEconomyIndex.Ingestion.Tests.Shared.Testing;

namespace VirtualEconomyIndex.Ingestion.Tests.Connectors.SteamInventory;

public sealed class SteamInventoryClientTests : IDisposable
{
    private const string Profile = "76561190000000001";
    private const string InventoryPrefix = "/inventory/" + Profile + "/730/2?l=english&count=2000";
    private const string ProfilePrefix = "/id/example/?xml=1";

    private readonly RecordedResponseHandler handler = new();
    private readonly FakeTimeProvider time = new(ConnectorTestHarness.StartTime);
    private readonly ServiceProvider provider;
    private readonly ISteamInventoryClient client;

    public SteamInventoryClientTests()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Ingestion.SteamInventory.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Connectors:SteamInventory:RateLimit:TokenLimit"] = "1000" })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(time);
        services.AddSteamInventory(configuration);
        services.AddHttpClient(SteamInventoryClient.ConnectorName).ConfigurePrimaryHttpMessageHandler(() => handler);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        client = provider.GetRequiredService<ISteamInventoryClient>();
    }

    public void Dispose()
    {
        provider.Dispose();
        handler.Dispose();
    }

    [Fact]
    public async Task Every_page_is_read_and_equal_names_are_added_up()
    {
        handler.Map(HttpMethod.Get, InventoryPrefix, Fixture("first-page-documentation-example.json"));
        handler.Map(HttpMethod.Get, InventoryPrefix + "&start_assetid=1", Fixture("last-page-documentation-example.json"));

        var result = await client.FetchAsync(Profile, "cs2", CancellationToken.None);

        Assert.Equal(SteamInventoryStatus.Done, result.Status);
        Assert.Equal([new SteamInventoryLine("Kilowatt Case", 4), new SteamInventoryLine("AK-47 | Redline (Field-Tested)", 1)], result.Lines);
        Assert.Equal(2, handler.ReceivedRequests.Count);
        Assert.All(handler.ReceivedRequests, request => Assert.False(request.Headers.Contains("Cookie")));
    }

    [Fact]
    public async Task An_empty_inventory_is_a_result_without_lines()
    {
        handler.Map(HttpMethod.Get, InventoryPrefix, Fixture("empty-documentation-example.json"));

        var result = await client.FetchAsync(Profile, "cs2", CancellationToken.None);

        Assert.Equal(SteamInventoryStatus.Done, result.Status);
        Assert.Empty(result.Lines);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, SteamInventoryStatus.PrivateInventory)]
    [InlineData(HttpStatusCode.Unauthorized, SteamInventoryStatus.PrivateInventory)]
    [InlineData(HttpStatusCode.NotFound, SteamInventoryStatus.NotFound)]
    public async Task A_refused_inventory_has_its_reason_and_never_stops_the_next_visitor(HttpStatusCode statusCode, SteamInventoryStatus expected)
    {
        handler.MapStatus(HttpMethod.Get, InventoryPrefix, statusCode);

        Assert.Equal(expected, (await client.FetchAsync(Profile, "cs2", CancellationToken.None)).Status);
        Assert.Equal(expected, (await client.FetchAsync(Profile, "cs2", CancellationToken.None)).Status);
        Assert.Equal(2, handler.ReceivedRequests.Count);
    }

    [Fact]
    public async Task After_too_many_requests_nothing_is_sent_until_the_pause_is_over()
    {
        handler.MapStatus(HttpMethod.Get, InventoryPrefix, HttpStatusCode.TooManyRequests);

        Assert.Equal(SteamInventoryStatus.SourceUnavailable, (await client.FetchAsync(Profile, "cs2", CancellationToken.None)).Status);
        Assert.Equal(SteamInventoryStatus.SourceUnavailable, (await client.FetchAsync(Profile, "cs2", CancellationToken.None)).Status);
        Assert.Single(handler.ReceivedRequests);

        time.Advance(TimeSpan.FromHours(2));
        handler.Map(HttpMethod.Get, InventoryPrefix, Fixture("empty-documentation-example.json"));
        Assert.Equal(SteamInventoryStatus.Done, (await client.FetchAsync(Profile, "cs2", CancellationToken.None)).Status);
    }

    [Fact]
    public async Task An_unreadable_answer_is_unavailable()
    {
        handler.Map(HttpMethod.Get, InventoryPrefix, Fixture("profile-documentation-example.xml"));

        Assert.Equal(SteamInventoryStatus.SourceUnavailable, (await client.FetchAsync(Profile, "cs2", CancellationToken.None)).Status);
    }

    [Fact]
    public async Task A_profile_name_is_resolved_to_its_identifier()
    {
        handler.Map(HttpMethod.Get, ProfilePrefix, Fixture("profile-documentation-example.xml"), contentType: "text/xml");

        Assert.Equal(new SteamProfileLookupResult(SteamInventoryStatus.Done, Profile), await client.ResolveProfileNameAsync("example", CancellationToken.None));
    }

    [Fact]
    public async Task An_unknown_profile_name_is_not_found_although_the_status_is_200()
    {
        handler.Map(HttpMethod.Get, ProfilePrefix, Fixture("profile-unknown-documentation-example.xml"), contentType: "text/xml");

        Assert.Equal(new SteamProfileLookupResult(SteamInventoryStatus.NotFound, null), await client.ResolveProfileNameAsync("example", CancellationToken.None));
    }

    private static string Fixture(string fileName) => FixturePath.For(SteamInventoryClient.ConnectorName, fileName);
}
