using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.ItemLists.List;

/// <summary>The weapon list with and without JavaScript (task WEB-019 step 6, convention W12 c), on the sample data set.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class ItemListPageEndToEndTests(SiteFixture site)
{
    private const string ListPath = "/cs2/rifles/ak-47/";

    [Fact]
    public async Task The_weapon_list_shows_its_items_sorts_by_price_and_ends_at_its_last_page()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, ListPath, async page =>
        {
            var firstRow = page.Locator("table.data-table tbody tr").First;
            Assert.True(await page.Locator("table.data-table").GetByText("AK-47 | Redline").CountAsync() >= 1, "Redline is not listed.");
            var before = await firstRow.Locator("th a").InnerTextAsync();

            await page.GetByRole(Microsoft.Playwright.AriaRole.Link, new() { Name = "Price: low to high" }).ClickAsync();
            await page.WaitForURLAsync("**sort=price**");

            Assert.NotEqual(before, await firstRow.Locator("th a").InnerTextAsync());
            var missing = await page.APIRequest.GetAsync(new Uri(new Uri(page.Url), ListPath + "?page=99").ToString());
            Assert.Equal(404, missing.Status);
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
