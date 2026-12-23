using System.Data.Common;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Movers.List;

/// <summary>The movers pages with the sample data (WEB-032 step 6).</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class MoversListTests(SiteFixture site, MoversListTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<MoversListTests.SampleDataLoaded>
{
    [Fact]
    public async Task The_gainers_page_ranks_rises_switches_the_window_and_is_linked_from_the_losers_page()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, "/cs2/movers/gainers/", async page =>
        {
            var firstRow = page.Locator(".data-table tbody tr").First;
            Assert.Equal("1", (await firstRow.Locator("th").InnerTextAsync()).Trim());

            // The first cell with a percentage is the change; the column of pictures is missing in the sample data.
            Assert.StartsWith("+", (await firstRow.Locator("td", new LocatorLocatorOptions { HasTextString = "%" }).First.InnerTextAsync()).Trim(), StringComparison.Ordinal);

            await page.Locator("main .choice-control a", new PageLocatorOptions { HasTextString = "7 days" }).ClickAsync();
            await page.WaitForURLAsync("**/cs2/movers/gainers/?window=7-days");
            Assert.Equal("7 days", (await page.Locator("main .choice-control a[aria-current='true']").InnerTextAsync()).Trim());

            await page.Locator("main a[href='/cs2/movers/losers/']").ClickAsync();
            await page.WaitForURLAsync("**/cs2/movers/losers/");
            Assert.True(await page.Locator("main a[href='/cs2/movers/gainers/']").CountAsync() > 0);
        });
    }

    /// <summary>
    /// Runs <c>--seed-sample-data</c> once for the class, then stores the two movers page states. The sample data has
    /// none, and a page without one is a 404; the index state job is not run because it would change other pages' states.
    /// </summary>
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
            if (process.ExitCode != 0)
            {
                return;
            }

            await AddPageStatesAsync(siteFolder);
            Loaded = true;
        }

        public Task DisposeAsync() => Task.CompletedTask;

        /// <summary>This project references no database package, so the driver the application was built with is loaded from its output.</summary>
        private static async Task AddPageStatesAsync(string siteFolder)
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VirtualEconomyIndex");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                var settings = await File.ReadAllTextAsync(Path.Combine(siteFolder, "src", "VirtualEconomyIndex.Web", "appsettings.Development.json"));
                using var document = JsonDocument.Parse(settings);
                connectionString = document.RootElement.GetProperty("ConnectionStrings").GetProperty("VirtualEconomyIndex").GetString();
            }

            // bin/<configuration>/net10.0 of this test project names the configuration the application was built in too.
            var outputDirectory = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
            var driver = Assembly.LoadFrom(Path.Combine(
                siteFolder, "src", "VirtualEconomyIndex.Web", "bin", outputDirectory.Parent!.Name, outputDirectory.Name, "MySqlConnector.dll"));
            await using var connection = (DbConnection)Activator.CreateInstance(driver.GetType("MySqlConnector.MySqlConnection", throwOnError: true)!, connectionString)!;
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT IGNORE INTO page_index_states
                    (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc)
                SELECT UTC_TIMESTAMP(), 'Movers', identifier, identifier, CONCAT('/cs2/movers/', direction, '/'), 'NoIndex', 1, 0, UTC_TIMESTAMP()
                FROM games CROSS JOIN (SELECT 'gainers' AS direction UNION ALL SELECT 'losers') AS directions
                WHERE games.slug = 'cs2'
                """;
            await command.ExecuteNonQueryAsync();
        }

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
