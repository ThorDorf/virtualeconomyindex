using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Items.PriceHistory;

/// <summary>
/// The price history of the item page with and without JavaScript (task WEB-021 step 4, convention W12 c). The test loads
/// the sample data set first, which does nothing when the database already has items.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class PriceHistoryEndToEndTests(SiteFixture site)
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";

    [Fact]
    public async Task The_chart_and_its_data_table_are_there_and_the_chosen_range_keeps_the_bare_canonical()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, RedlinePath + "?range=30-days", async page =>
        {
            var chart = page.Locator("figure#chart");
            await chart.ScrollIntoViewIfNeededAsync();
            Assert.True(await chart.Locator("svg.price-chart__plot").IsVisibleAsync());
            Assert.Equal(1, await chart.Locator("details table").CountAsync());
            Assert.Equal("30 days", (await chart.Locator("nav a[aria-current='true']").InnerTextAsync()).Trim());
            var canonical = await page.Locator("link[rel='canonical']").GetAttributeAsync("href");
            Assert.EndsWith(RedlinePath, canonical, StringComparison.Ordinal);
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
