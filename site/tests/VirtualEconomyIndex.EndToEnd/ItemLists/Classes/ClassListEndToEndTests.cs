using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.ItemLists.Classes;

/// <summary>The sticker list with and without JavaScript (task WEB-025, convention W12 c), on the sample data set.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class ClassListEndToEndTests(SiteFixture site)
{
    private const string ListPath = "/cs2/stickers/";

    [Fact]
    public async Task A_finish_keeps_its_stickers_and_a_team_without_one_is_not_found()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, ListPath, async page =>
        {
            await page.Locator(".item-list-controls__filters > summary").ClickAsync();
            await page.Locator("select[name='finish']").SelectOptionAsync("foil");
            await page.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Apply filters" }).ClickAsync();
            await page.WaitForURLAsync("**finish=foil**");

            Assert.True(await page.Locator(".item-grid > li").CountAsync() >= 1, "The foil stickers are not listed.");
            var missing = await page.APIRequest.GetAsync(new Uri(new Uri(page.Url), ListPath + "?team=fnatic").ToString());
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
