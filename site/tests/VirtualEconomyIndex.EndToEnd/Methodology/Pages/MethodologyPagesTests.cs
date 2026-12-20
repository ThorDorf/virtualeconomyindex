using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Methodology.Pages;

/// <summary>
/// <c>/methodology/cs2-100/</c> shows its formula heading and the change log table (WEB-012 step 5). The only methodology
/// row of the sample data is that of <c>cs2-100</c>, and its file is a draft until the review pass, so the application runs
/// with <c>Content:ShowDrafts</c> and the sample data is loaded first (<c>--seed-sample-data</c>; it does nothing when the
/// database already has items). The hub and the page of <c>reference-price</c> have no stored row in the sample data, so the
/// link from the hub to that page is checked by the integration test, which stores the rows itself.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class MethodologyPagesTests(SiteFixture site, MethodologyPagesTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<MethodologyPagesTests.SampleDataLoaded>
{
    private const string ShowDraftsVariableName = "Content__ShowDrafts";
    private const string ScriptHashVariableName = "Security__ContentSecurityPolicy__ScriptHashes__0";

    /// <summary>
    /// The hash of the inline no-flash head script (<c>ThemeHeadScript.ContentSecurityPolicyHash</c>). The policy still says
    /// <c>script-src 'self'</c> because the follow-up of DES-011 and FND-014 (list the hash in <c>Security:ContentSecurityPolicy:ScriptHashes</c>)
    /// is not done, so every page with the layout logs a console error that <see cref="PageSmoke"/> rejects. Remove this
    /// setting and the constant when that follow-up lands.
    /// </summary>
    private const string ThemeHeadScriptHash = "sha256-Y4da2lmCaWZzu73a15L5RxVAOVQY3udO46W4haI7ZxA=";

    /// <summary>Runs when the test assembly loads, before the shared fixture starts the application, so that the application inherits the settings.</summary>
    [ModuleInitializer]
    internal static void ConfigureApplication()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(ShowDraftsVariableName)))
        {
            Environment.SetEnvironmentVariable(ShowDraftsVariableName, "true");
        }

        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(ScriptHashVariableName)))
        {
            Environment.SetEnvironmentVariable(ScriptHashVariableName, ThemeHeadScriptHash);
        }
    }

    [Fact]
    public async Task A_metric_page_shows_the_formula_heading_and_the_change_log_table()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, "/methodology/cs2-100/", async metric =>
        {
            Assert.Equal("How VEI CS2 100 is calculated", (await metric.Locator("h1").InnerTextAsync()).Trim());
            Assert.True(await metric.Locator("h2", new PageLocatorOptions { HasTextString = "Formula" }).CountAsync() > 0);
            Assert.True(await metric.Locator("section[aria-labelledby='methodology-change-log-heading'] table tbody tr").CountAsync() > 0);
            Assert.True(await metric.Locator("nav[aria-label] a[href='/methodology/']").CountAsync() > 0);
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
