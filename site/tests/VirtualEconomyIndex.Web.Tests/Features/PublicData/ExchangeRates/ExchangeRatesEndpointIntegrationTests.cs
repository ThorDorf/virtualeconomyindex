using System.Net;
using System.Text.Json;
using MySqlConnector;
using Testcontainers.MySql;
using VirtualEconomyIndex.Web.Features.PublicData.ExchangeRates;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.PublicData.ExchangeRates;

/// <summary>
/// The Web host against MySQL 8.4 in a container, migrated by the host. The migrations seed the currencies (Euro is
/// identifier 2, selectable); the test writes one rate for it and then asks the endpoint again with a fresh host, because the
/// query cache and the output cache of a host keep what they read first.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ExchangeRatesEndpointIntegrationTests : IAsyncLifetime
{
    private const int EuroCurrencyIdentifier = 2;

    private readonly MySqlContainer container = new MySqlBuilder("mysql:8.4")
        .WithDatabase("virtualeconomyindex")
        .WithUsername("root")
        .WithPassword("exchange-rates-endpoint")
        .WithCommand("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci")
        .Build();

    public Task InitializeAsync() => container.StartAsync();

    public async Task DisposeAsync() => await container.DisposeAsync();

    [Fact]
    public async Task The_endpoint_answers_the_rates_in_the_expected_shape_with_the_cache_header_and_no_cookie()
    {
        using var migratedHost = new HostingWebApplicationFactory(container.GetConnectionString(), new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = "true",
        });
        using (var emptyClient = migratedHost.CreateClient())
        using (var emptyResponse = await emptyClient.GetAsync(ExchangeRatesEndpointModule.Path))
        {
            Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
            Assert.Equal("""{"base":"USD","rates":{}}""", await emptyResponse.Content.ReadAsStringAsync());
        }

        await InsertEuroRateAsync(0.95m);

        using var host = new HostingWebApplicationFactory(container.GetConnectionString());
        using var client = host.CreateClient();
        using var response = await client.GetAsync(ExchangeRatesEndpointModule.Path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("public, max-age=3600, s-maxage=3600", response.Headers.CacheControl?.ToString());
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal("""{"base":"USD","rates":{"EUR":0.95}}""", body);

        using var document = JsonDocument.Parse(body);
        Assert.Equal(["base", "rates"], document.RootElement.EnumerateObject().Select(property => property.Name));
    }

    private async Task InsertEuroRateAsync(decimal unitsPerDollar)
    {
        await using var connection = new MySqlConnection(container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO exchange_rates (currency_identifier, rate_date, units_per_united_states_dollar, source_name, imported_at_utc)
            VALUES (@currencyIdentifier, '2027-01-01', @units, 'EuropeanCentralBank', '2027-01-01 16:00:00')
            """;
        command.Parameters.AddWithValue("@currencyIdentifier", EuroCurrencyIdentifier);
        command.Parameters.AddWithValue("@units", unitsPerDollar);
        await command.ExecuteNonQueryAsync();
    }
}
