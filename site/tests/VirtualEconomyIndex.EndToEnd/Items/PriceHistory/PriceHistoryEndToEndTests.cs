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
            var stage = page.Locator("#chart");
            Assert.True(await stage.Locator("svg.stage-graph__plot").IsVisibleAsync());
            Assert.Equal(1, await page.Locator("[aria-label='Price history'] details table").CountAsync());
            Assert.Equal("1M", (await stage.Locator(".item-stage__actions nav a[aria-current='true']").InnerTextAsync()).Trim());

            // Moving over the graph reads the price of that day; leaving it brings the current price back.
            if (await page.EvaluateAsync<bool>("() => matchMedia('(scripting: enabled)').matches"))
            {
                var note = stage.Locator("[data-stage-note]");
                var basis = await note.InnerTextAsync();
                var graph = await stage.Locator(".stage-graph").BoundingBoxAsync();
                await page.Mouse.MoveAsync(graph!.X + (graph.Width / 2), graph.Y + (graph.Height * 0.8f));
                Assert.NotEqual(basis, await note.InnerTextAsync());
                await page.Mouse.MoveAsync(graph.X + (graph.Width / 2), 5);
                Assert.Equal(basis, await note.InnerTextAsync());
            }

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
