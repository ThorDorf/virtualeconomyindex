using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Containers.Case;

/// <summary>
/// The case page with and without JavaScript (task WEB-027 step 5, convention W12 c). The site of the end-to-end run starts
/// on an empty database, so the test first loads the sample data set with the host command <c>--seed-sample-data</c>,
/// which does nothing when the database already has items.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class CasePageEndToEndTests(SiteFixture site)
{
    private const string KilowattPath = "/cs2/cases/kilowatt-case/";

    [Fact]
    public async Task The_case_page_shows_the_heading_the_case_price_and_the_marketplaces()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, KilowattPath, async page =>
        {
            Assert.Equal("Kilowatt Case", (await page.Locator("h1").InnerTextAsync()).Trim());
            Assert.StartsWith("$", await page.Locator("[data-stage] .price-display__value").InnerTextAsync(), StringComparison.Ordinal);
            Assert.True(await page.Locator(".marketplace-comparison-table tbody tr").CountAsync() >= 1, "The marketplace comparison has no row.");
            Assert.True(await page.Locator("a.item-stage__button").CountAsync() == 1, "The button of the case page is missing.");
            Assert.True(await page.Locator(".case-contents a.item-card__link").CountAsync() >= 1, "The contents of the case are missing.");
            Assert.True(await page.Locator("[data-stage] .stage-graph").CountAsync() == 1, "The price line is missing.");
            Assert.True(await page.Locator("section[aria-labelledby=related-cases-heading] a.item-card__link").CountAsync() >= 1, "The page has no other case to go to.");
            Assert.Equal(6, await page.Locator("section[aria-labelledby=case-expected-value-heading] .statistic-tile").CountAsync());
            Assert.True(await page.Locator("section[aria-labelledby=case-expected-value-heading] tbody a[href^='/cs2/items/']").CountAsync() >= 1, "The table of what each item adds has no link to an item.");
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
