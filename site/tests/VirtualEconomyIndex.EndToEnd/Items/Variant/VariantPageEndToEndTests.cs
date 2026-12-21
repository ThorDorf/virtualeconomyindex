using System.Diagnostics;
using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Items.Variant;

/// <summary>
/// The variant page with and without JavaScript (task WEB-024 step 5, convention W12 c). The sample data set has no page
/// state row of page type <c>Variant</c> (every variant page is <c>Hidden</c>), and the end-to-end project has no way to
/// write one, so the page answers 404 here and the page smoke run (status 200, one h1) cannot start on it: the content of a
/// released variant page is asserted by the integration tests. This class proves that the real application answers 404 for
/// an unknown variant, a hidden variant and an unknown item,.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class VariantPageEndToEndTests(SiteFixture site)
{
    [Theory]
    [InlineData("/cs2/items/ak-47-redline/unknown/")]
    [InlineData("/cs2/items/ak-47-redline/field-tested/")]
    [InlineData("/cs2/items/no-such-item/field-tested/")]
    public async Task A_variant_page_that_is_unknown_or_not_released_answers_404_with_and_without_JavaScript(string path)
    {
        await SeedSampleDataAsync();

        foreach (var javaScriptEnabled in new[] { true, false })
        {
            var page = await site.NewPageAsync(javaScriptEnabled);
            try
            {
                var response = await page.GotoAsync(path, new PageGotoOptions { WaitUntil = WaitUntilState.Load });

                Assert.NotNull(response);
                Assert.True(response.Status == 404, $"GET {path} (JavaScript {(javaScriptEnabled ? "on" : "off")}) returned {response.Status}.");
            }
            finally
            {
                await page.Context.CloseAsync();
            }
        }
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
