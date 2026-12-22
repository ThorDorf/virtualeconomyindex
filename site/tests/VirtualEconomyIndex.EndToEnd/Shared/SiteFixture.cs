using System.Diagnostics;
using Microsoft.Playwright;

#pragma warning disable CA1716 // The folder name "Shared" is fixed by task FND-020.
namespace VirtualEconomyIndex.EndToEnd.Shared;

/// <summary>
/// Starts the real application (unless <c>END_TO_END_BASE_ADDRESS</c> names one that already runs) and one headless
/// Chromium, and stops both on dispose. Page tests join the "Site" collection and call <see cref="NewPageAsync"/>.
/// </summary>
public sealed class SiteFixture : IAsyncLifetime
{
    public const string BaseAddressVariableName = "END_TO_END_BASE_ADDRESS";
    private const string DefaultBaseAddress = "http://127.0.0.1:5198";
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(90);

    private Process? applicationProcess;
    private IPlaywright? playwright;
    private IBrowser? browser;

    public Uri BaseAddress { get; private set; } = new(DefaultBaseAddress);

    public Task InitializeAsync() => StartAsync();

    public Task DisposeAsync() => StopAsync();

    /// <summary>A visitor who has declined cookies, so the cookie choice covers nothing; <paramref name="firstVisit"/> leaves the choice open.</summary>
    public async Task<IPage> NewPageAsync(bool javaScriptEnabled = true, bool firstVisit = false)
    {
        var context = await browser!.NewContextAsync(new BrowserNewContextOptions
        {
            Locale = "en-US",
            JavaScriptEnabled = javaScriptEnabled,
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
            BaseURL = BaseAddress.ToString(),
        });
        if (!firstVisit)
        {
            await context.AddCookiesAsync([new Cookie { Name = "cookie-choice", Value = "declined.1.2026-12-22", Url = BaseAddress.ToString() }]);
        }

        return await context.NewPageAsync();
    }

    private async Task StartAsync()
    {
        var configuredAddress = Environment.GetEnvironmentVariable(BaseAddressVariableName);
        if (!string.IsNullOrWhiteSpace(configuredAddress))
        {
            BaseAddress = new Uri(configuredAddress);
        }
        else
        {
            applicationProcess = StartApplication("--urls", DefaultBaseAddress);
        }

        await WaitUntilHealthyAsync();
        if (applicationProcess is not null)
        {
            await ImportContentAsync();
        }

        playwright = await Playwright.CreateAsync();
        try
        {
            browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        }
        catch (PlaywrightException exception)
        {
            throw new InvalidOperationException(
                "Chromium could not be started. Install it with: pwsh site/tests/VirtualEconomyIndex.EndToEnd/bin/Debug/net10.0/playwright.ps1 install --with-deps chromium",
                exception);
        }
    }

    /// <summary>Content pages answer 404 until the import job has read the files of <c>content/</c>.</summary>
    private static async Task ImportContentAsync()
    {
        using var import = StartApplication("--", "--run-job", "ContentMetadataImportJob");
        await import.WaitForExitAsync();
        if (import.ExitCode != 0)
        {
            throw new InvalidOperationException($"The content import stopped with exit code {import.ExitCode}.");
        }
    }

    private static Process StartApplication(params string[] lastArguments)
    {
        var siteFolder = FindSiteFolder();
        var startInformation = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = siteFolder,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        string[] arguments = ["run", "--project", "src/VirtualEconomyIndex.Web", "--no-build", "--no-launch-profile", .. lastArguments];
        foreach (var argument in arguments)
        {
            startInformation.ArgumentList.Add(argument);
        }

        startInformation.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";

        // Every test request comes from 127.0.0.1, so the production page limit (120 per minute per address) answers
        // 429 once the suite loads more pages than that; the tests measure pages, not the limiter.
        startInformation.Environment["RateLimiting__Pages__PermitLimit"] = "100000";
        startInformation.Environment["Content__Directory"] = Path.GetFullPath(Path.Combine(siteFolder, "..", "content"));
        startInformation.Environment["Analytics__GoogleAnalyticsHostName"] = new Uri(DefaultBaseAddress).Host;
        var process = Process.Start(startInformation)
            ?? throw new InvalidOperationException("The application process did not start.");

        // Unread redirected output would fill the pipe and block the application.
        process.OutputDataReceived += static (_, _) => { };
        process.ErrorDataReceived += static (_, _) => { };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private async Task WaitUntilHealthyAsync()
    {
        using var client = new HttpClient { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTimeOffset.UtcNow + StartTimeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (applicationProcess is { HasExited: true })
            {
                throw new InvalidOperationException(
                    $"The application stopped with exit code {applicationProcess.ExitCode} before /health answered. Build it first and start the local database.");
            }

            try
            {
                using var response = await client.GetAsync("/health");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }

        throw new TimeoutException(
            $"GET /health at {BaseAddress} did not answer 200 within {StartTimeout.TotalSeconds:0} seconds. The application needs the local or continuous-integration database.");
    }

    private async Task StopAsync()
    {
        if (browser is not null)
        {
            await browser.CloseAsync();
        }

        playwright?.Dispose();

        if (applicationProcess is { HasExited: false })
        {
            applicationProcess.Kill(entireProcessTree: true);
            await applicationProcess.WaitForExitAsync();
        }

        applicationProcess?.Dispose();
    }

    private static string FindSiteFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "VirtualEconomyIndex.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The site folder (the one holding VirtualEconomyIndex.slnx) was not found above the test output folder.");
    }
}
