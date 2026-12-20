using System.Diagnostics;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.AllItems.List;

/// <summary>
/// <c>/cs2/all-items/</c> lists the sample items with their links (WEB-045 step 5). The sample data is loaded first with
/// <c>--seed-sample-data</c>, which does nothing when the database already has items, as the methodology pages do.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class AllItemsListTests(SiteFixture site, AllItemsListTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<AllItemsListTests.SampleDataLoaded>
{
    private const string NoIndexItemPath = "/cs2/items/sticker-crown-foil/";

    [Fact]
    public async Task The_all_items_page_links_the_ak_47_redline_item_and_not_the_noindex_item()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, "/cs2/all-items/", async page =>
        {
            Assert.Equal("All Counter-Strike 2 items", (await page.Locator("h1").InnerTextAsync()).Trim());
            Assert.True(await page.Locator("a[href='/cs2/items/ak-47-redline/']").CountAsync() > 0);
            Assert.Equal(0, await page.Locator($"a[href='{NoIndexItemPath}']").CountAsync());
        });
    }

    /// <summary>Runs <c>--seed-sample-data</c> once for the class.</summary>
    public sealed class SampleDataLoaded : IAsyncLifetime
    {
        private static readonly TimeSpan SeedTimeout = TimeSpan.FromMinutes(3);

        public bool Loaded { get; private set; }

        public string Output { get; private set; } = string.Empty;

        public async Task InitializeAsync()
        {
            var siteFolder = FindFolderHolding("VirtualEconomyIndex.slnx");
            var startInformation = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = siteFolder,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            foreach (var argument in new[]
            {
                "run", "--project", "src/VirtualEconomyIndex.Web", "--no-build", "--no-launch-profile", "--", "--seed-sample-data",
            })
            {
                startInformation.ArgumentList.Add(argument);
            }

            startInformation.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";

            using var process = Process.Start(startInformation)
                ?? throw new InvalidOperationException("The sample data process did not start.");
            var standardOutput = process.StandardOutput.ReadToEndAsync();
            var standardError = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(SeedTimeout);
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                Output = "The sample data load did not finish within " + SeedTimeout;
                return;
            }

            Output = await standardOutput + await standardError;
            Loaded = process.ExitCode == 0;
        }

        public Task DisposeAsync() => Task.CompletedTask;

        private static string FindFolderHolding(string fileName)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, fileName)))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new InvalidOperationException($"The folder holding {fileName} was not found above the test output folder.");
        }
    }
}
