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
    public async Task The_sample_case_shows_its_expected_value_and_the_items_that_add_most()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/cs2/cases/kilowatt-case/", UriKind.Relative)));
        var section = document.QuerySelector("section[aria-labelledby=case-expected-value-heading]")!;

        Assert.StartsWith("$", section.QuerySelector(".expected-value__number")!.TextContent.Trim(), StringComparison.Ordinal);
        Assert.Contains("to open: case $", section.TextContent, StringComparison.Ordinal);
        Assert.NotNull(section.QuerySelector("a[href='/methodology/case-expected-value/']"));

        var shares = section.QuerySelectorAll(".expected-value__item > .numeric")
            .Select(share => decimal.Parse(share.TextContent.Trim()[..^1], CultureInfo.InvariantCulture))
            .ToList();
        Assert.InRange(shares.Count, 1, 5);
        Assert.Equal(shares.OrderDescending(), shares);

        var links = section.QuerySelectorAll("a.expected-value__name").Concat(document.QuerySelectorAll(".case-contents a.item-card__link"))
            .Select(link => link.GetAttribute("href")!)
            .Distinct()
            .ToList();
        Assert.NotEmpty(links);
        foreach (var link in links)
        {
            using var response = await client.GetAsync(new Uri(link, UriKind.Relative));
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{link} answered {response.StatusCode}.");
        }

        Assert.All(document.QuerySelectorAll(".case-contents__tier"), tier => Assert.Contains("of openings", tier.TextContent, StringComparison.Ordinal));
    }
}
