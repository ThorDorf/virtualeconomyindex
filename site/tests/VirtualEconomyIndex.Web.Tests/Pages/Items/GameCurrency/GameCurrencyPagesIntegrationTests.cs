using AngleSharp.Html.Parser;
using CatalogueItem = VirtualEconomyIndex.Domain.Catalogue.Item;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.GameCurrency;

/// <summary>
/// The pages of a game with its own currency show it everywhere and never a dollar (decision URL-3). The sample database has the
/// prices of one game only, so the test gives that game a currency of its own.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameCurrencyPagesIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await SetGameCurrencyAsync("(SELECT identifier FROM currencies WHERE code = 'OSRSCOINS')");
        await SetVariantStateAsync("field-tested", IndexState.Indexable);
    }

    public async Task DisposeAsync()
    {
        // The reset of the fixture leaves the games as they are.
        await SetGameCurrencyAsync("NULL");
        await fixture.ResetAsync();
    }

    [Theory]
    [InlineData("/cs2/rifles/")]
    [InlineData("/cs2/items/ak-47-redline/")]
    [InlineData("/cs2/items/ak-47-redline/field-tested/")]
    public async Task No_dollar_is_on_the_page_and_no_price_can_be_converted(string path)
    {
        using var factory = new HostingWebApplicationFactory(
            fixture.ConnectionString,
            new Dictionary<string, string?> { ["StructuredData:VariantProduct:Mode"] = "All" });
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri(path, UriKind.Relative));
        var document = new HtmlParser().ParseDocument(html);
        var main = document.QuerySelector("main")!;
        var facts = string.Concat(document.QuerySelectorAll("title, meta, script[type='application/ld+json']").Select(element => element.OuterHtml));

        Assert.Contains(" gp", main.TextContent, StringComparison.Ordinal);
        Assert.Null(main.QuerySelector("[data-currency-amount]"));
        Assert.All(new[] { main.TextContent, facts }, text =>
        {
            Assert.DoesNotContain("$", text, StringComparison.Ordinal);
            Assert.DoesNotContain("USD", text, StringComparison.Ordinal);
            Assert.DoesNotContain("dollar", text, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task The_item_page_lists_the_price_of_every_market_in_the_game_without_a_link_to_a_shop()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/items/ak-47-redline/", UriKind.Relative)));
        var section = document.QuerySelector("section[aria-labelledby='exchange-prices-heading']")!;

        Assert.True(section.QuerySelectorAll("tbody tr").Length >= 2);
        Assert.All(section.QuerySelectorAll("tbody tr"), row => Assert.Contains(" gp", row.TextContent, StringComparison.Ordinal));
        Assert.Empty(section.QuerySelectorAll("a[href^='http']"));
    }

    [Fact]
    public async Task A_price_that_a_player_reported_is_as_old_as_the_report()
    {
        var reportedAtUtc = DatabaseFixture.SampleNowUtc.AddHours(-7);
        await ExecuteAsync(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"UPDATE marketplace_listing_summaries SET reported_at_utc = '{reportedAtUtc:yyyy-MM-dd HH:mm:ss}'"));
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/items/ak-47-redline/", UriKind.Relative)));
        var times = document.QuerySelectorAll("section[aria-labelledby='exchange-prices-heading'] tbody time, .item-stage__note time").Select(element => element.GetAttribute("datetime")!).ToList();

        Assert.True(times.Count >= 3);
        Assert.All(times, time => Assert.StartsWith(reportedAtUtc.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), time, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-7, true)]
    [InlineData(-10000, false)]
    public async Task A_price_reported_in_one_market_names_it_until_the_report_is_too_old(int hours, bool isShown)
    {
        await ExecuteAsync("DELETE FROM marketplace_listing_summaries WHERE marketplace_identifier <> (SELECT identifier FROM marketplaces WHERE slug = 'skinport')");
        await ExecuteAsync(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"UPDATE marketplace_listing_summaries SET reported_at_utc = '{DatabaseFixture.SampleNowUtc.AddHours(hours):yyyy-MM-dd HH:mm:ss}'"));
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/items/ak-47-redline/", UriKind.Relative)));

        Assert.Equal(isShown ? 1 : 0, document.QuerySelectorAll("section[aria-labelledby='exchange-prices-heading'] tbody tr").Length);
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The statements are constants of this class.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        Assert.True(await command.ExecuteNonQueryAsync() > 0);
    }

    private async Task SetGameCurrencyAsync(string currency)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // The value is a constant of this class.
        await using var command = new MySqlCommand($"UPDATE games SET native_currency_identifier = {currency} WHERE slug = 'cs2'", connection);
#pragma warning restore CA2100
        Assert.Equal(1, await command.ExecuteNonQueryAsync());
    }

    private async Task SetVariantStateAsync(string variantSlug, IndexState state)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var itemIdentifier = await database.Set<CatalogueItem>().Where(candidate => candidate.Slug == "ak-47-redline").Select(candidate => candidate.Identifier).SingleAsync();
        var variant = await database.Set<ItemVariant>()
            .SingleAsync(candidate => candidate.Slug == variantSlug && candidate.ItemIdentifier == itemIdentifier);
        database.Set<PageIndexState>().Add(new PageIndexState
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            PageType = PageType.Variant,
            GameIdentifier = variant.GameIdentifier,
            EntityIdentifier = variant.Identifier,
            UrlPath = $"/cs2/items/ak-47-redline/{variantSlug}/",
            State = state,
            PassesDataQuality = true,
            ContentChangedAtUtc = DatabaseFixture.SampleNowUtc,
        });
        await database.SaveChangesAsync();
    }
}
