using System.Diagnostics;
using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Tools;

/// <summary>
/// The trade-up calculator against the sample data (task TLS-018), with and without JavaScript. In the Phoenix collection the
/// two Restricted skins, P90 Trigon and FAMAS Sergeant, can only become the AK-47 Redline.
/// </summary>
[CollectionAttribute("Site")]
[Trait("Category", "EndToEnd")]
public sealed class TradeUpCalculatorEndToEndTests(SiteFixture site)
{
    private const string PagePath = "/cs2/tools/trade-up-calculator/";

    [Fact]
    public async Task Two_typed_rows_become_a_full_contract_and_a_short_link()
    {
        await SeedSampleDataAsync();

        await PageSmoke.RunAsync(site, PagePath, async page =>
        {
            await page.FillAsync("#i1-variant", "P90 | Trigon (Field-Tested)");
            await page.FillAsync("#i1-float", "0.20");
            await page.ClickAsync(".calculator__more > summary");
            await page.FillAsync("#i8-variant", "famas-sergeant.field-tested");
            await page.FillAsync("#i8-float", "0.30");
            await page.FillAsync("#i8-price", "1.50");
            await page.FillAsync("#i1-price", "2.00");
            await page.ClickAsync("form.calculator button[type=submit]");
            await page.WaitForURLAsync("**?i1=p90-trigon.field-tested:0.20:2.00&**");

            Assert.EndsWith("i10=famas-sergeant.field-tested:0.30:1.50&stattrak=0", page.Url.Split('#')[0], StringComparison.Ordinal);
            var result = page.Locator("output.calculator__results");
            Assert.Equal("$18.50", (await result.Locator(".calculator__facts dd").First.InnerTextAsync()).Trim());
            Assert.Equal("AK-47 | Redline", (await result.Locator("table.data-table tbody th a").InnerTextAsync()).Trim());
            Assert.Equal("100.0%", (await result.Locator("table.data-table tbody td").First.InnerTextAsync()).Trim());
        });
    }

    [Fact]
    public async Task A_result_is_updated_while_typing_and_a_mistake_is_explained()
    {
        await SeedSampleDataAsync();
        var page = await site.NewPageAsync();
        try
        {
            await page.GotoAsync(PagePath);
            var result = page.Locator("output.calculator__results");

            await page.FillAsync("#i1-variant", "awp-asiimov.field-tested");
            await page.FillAsync("#i1-float", "0.20");
            await Assertions.Expect(result).ToContainTextAsync("Covert items are not supported yet");

            await page.FillAsync("#i1-variant", "ak-47-redline.field-tested");
            await Assertions.Expect(result).ToContainTextAsync("AWP | Asiimov");
            Assert.Contains("i10=ak-47-redline.field-tested:0.20:", page.Url, StringComparison.Ordinal);
        }
        finally
        {
            await page.Context.CloseAsync();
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
