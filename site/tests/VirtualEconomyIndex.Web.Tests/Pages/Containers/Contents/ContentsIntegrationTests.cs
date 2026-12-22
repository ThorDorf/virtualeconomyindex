using System.Globalization;
using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Containers.Contents;

/// <summary>The contents and the expected value of the case page against the sample database (task WEB-028).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContentsIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task The_sample_case_shows_six_figures_and_items_whose_shares_add_up_to_100_percent()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/cases/kilowatt-case/", UriKind.Relative)));
        var section = document.QuerySelector("section[aria-labelledby=case-expected-value-heading]")!;

        Assert.Equal(
            ["Case price", "Key price", "Total cost", "Expected value", "Return on investment", "Chance of profit"],
            section.QuerySelectorAll(".statistic-tile__label").Select(label => label.ChildNodes.First().TextContent.Trim()));
        Assert.All(section.QuerySelectorAll(".statistic-tile"), tile =>
        {
            Assert.NotEmpty(tile.QuerySelector(".statistic-tile__value")!.TextContent.Trim());
            Assert.Equal("/methodology/case-expected-value/", tile.QuerySelector("a.statistic-tile__method")!.GetAttribute("href"));
        });

        var rows = section.QuerySelectorAll("table tbody tr");
        Assert.NotEmpty(rows);
        var shares = rows
            .Select(row => row.Children[^1].LastChild!.TextContent.Trim())
            .Where(text => text.EndsWith('%'))
            .Select(text => decimal.Parse(text[..^1], CultureInfo.InvariantCulture))
            .ToList();
        Assert.InRange(shares.Sum(), 100m - (0.05m * shares.Count), 100m + (0.05m * shares.Count));

        var links = section.QuerySelectorAll("table tbody a").Concat(document.QuerySelectorAll(".case-contents a.item-gallery__card"))
            .Select(link => link.GetAttribute("href")!)
            .Distinct()
            .ToList();
        Assert.NotEmpty(links);
        foreach (var link in links)
        {
            using var response = await client.GetAsync(new Uri(link, UriKind.Relative));
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{link} answered {response.StatusCode}.");
        }

        Assert.All(document.QuerySelectorAll(".case-contents a.item-gallery__card"), card => Assert.Contains("chance", card.TextContent, StringComparison.Ordinal));
    }
}
