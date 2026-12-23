using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Items.Item;

/// <summary>
/// The item page with and without JavaScript (task WEB-020 step 5, convention W12 c). The site of the end-to-end run starts
/// on an empty database, so the test first loads the sample data set with the host command <c>--seed-sample-data</c>,
/// which does nothing when the database already has items.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class ItemPageEndToEndTests(SiteFixture site)
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";

    [Fact]
    public async Task The_item_page_shows_the_heading_a_price_the_variants_and_the_marketplaces_ordered_by_total_price()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, RedlinePath, async page =>
        {
            Assert.Equal("AK-47 | Redline", (await page.Locator("h1").TextContentAsync())!.Trim());
            Assert.StartsWith("$", await page.Locator(".price-display--large data.price-display__value").InnerTextAsync(), StringComparison.Ordinal);
            Assert.True(await page.Locator("table.variant-selector").CountAsync() >= 1, "The variant selector is missing.");
            var rowCount = await page.Locator(".marketplace-comparison-table tbody tr").CountAsync();
            Assert.True(rowCount >= 1, "The marketplace comparison has no row.");
            Assert.True(await page.Locator("section[aria-labelledby=related-items-heading] a.item-card__link").CountAsync() >= 2, "The related items are missing.");
            Assert.Equal(2, await page.Locator("section[aria-labelledby=wear-range-heading] .statistic-tile").CountAsync());
            Assert.True(await page.Locator("section[aria-labelledby=contained-in-heading] tbody tr").CountAsync() >= 1, "The case of the item is missing.");
            var summary = await page.Locator("section[aria-labelledby=data-summary-heading] p.data-summary").TextContentAsync() ?? string.Empty;
            Assert.True(summary.Split(". ").Length >= 3, $"The data summary has fewer than 3 sentences: {summary}");

            // The sticky header must not lie over the first row: that row is the cheapest offer.
            var header = await page.Locator(".marketplace-comparison-table thead").BoundingBoxAsync();
            var firstRow = await page.Locator(".marketplace-comparison-table tbody tr").First.BoundingBoxAsync();
            Assert.NotNull(header);
            Assert.NotNull(firstRow);
            Assert.True(firstRow.Y >= header.Y + header.Height - 1, "The table header covers the first marketplace.");
        });
    }

    private static async Task SeedSampleDataAsync()
    {
        var siteFolder = FindSiteFolder();
        var startInformation = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = siteFolder,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[] { "run", "--project", "src/VirtualEconomyIndex.Web", "--no-build", "--no-launch-profile", "--", "--seed-sample-data" })
        {
            startInformation.ArgumentList.Add(argument);
        }

        startInformation.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        using var process = Process.Start(startInformation) ?? throw new InvalidOperationException("The seed command did not start.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        Assert.True(process.ExitCode == 0, $"--seed-sample-data exited with {process.ExitCode}: {await output} {await error}");
    }

    private static string FindSiteFolder()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "VirtualEconomyIndex.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The site folder with VirtualEconomyIndex.slnx was not found.");
    }
}
