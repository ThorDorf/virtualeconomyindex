using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Collections.Collection;

/// <summary>
/// The collection page with and without JavaScript (task WEB-031 step 5, convention W12 c). The site of the end-to-end run
/// starts on an empty database, so the test first loads the sample data set with the host command
/// <c>--seed-sample-data</c>, which does nothing when the database already has items.
/// </summary>
[CollectionAttribute("Site")]
[Trait("Category", "EndToEnd")]
public sealed class CollectionPageEndToEndTests(SiteFixture site)
{
    private const string KilowattPath = "/cs2/collections/the-kilowatt-collection/";

    [Fact]
    public async Task The_collection_page_shows_the_stage_and_cards_that_link_to_item_pages()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, KilowattPath, async page =>
        {
            Assert.Equal("The Kilowatt Collection", (await page.Locator("h1").InnerTextAsync()).Trim());
            Assert.StartsWith("$", await page.Locator("[data-stage] .price-display__value").InnerTextAsync(), StringComparison.Ordinal);
            var links = page.Locator("section[aria-labelledby=collection-items-heading] a.item-card__link");
            Assert.True(await links.CountAsync() >= 1, "The collection shows no item.");
            Assert.StartsWith("/cs2/items/", await links.First.GetAttributeAsync("href"), StringComparison.Ordinal);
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
