using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Marketplaces.Profile;

/// <summary>The marketplace profile with and without JavaScript (task WEB-036 step 4, convention W12 c).</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class MarketplaceProfileEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task The_profile_shows_the_heading_the_seller_fee_tile_and_the_fee_table()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, "/marketplaces/skinport/", async page =>
        {
            Assert.Equal("Skinport", (await page.Locator("h1").InnerTextAsync()).Trim());
            Assert.Contains("Seller fee", await page.Locator("dl.statistic-grid").InnerTextAsync(), StringComparison.OrdinalIgnoreCase);
            Assert.True(await page.Locator("table tbody th").GetByText("Seller fee").CountAsync() == 1, "The fee table has no seller fee row.");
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
