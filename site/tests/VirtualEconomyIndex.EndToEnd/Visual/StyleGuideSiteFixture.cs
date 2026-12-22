using System.Diagnostics;
using Microsoft.Playwright;

namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>
/// Serves the style guide for the visual, accessibility and behaviour tests. When <c>VISUAL_TEST_BASE_ADDRESS</c> is set,
/// it uses that running site; otherwise it starts
/// <c>dotnet run --project site/src/VirtualEconomyIndex.Web --no-build --urls http://127.0.0.1:5199</c> with the style
/// guide switched on and waits until <c>GET /style-guide/</c> answers 200. It owns one headless Chromium.
/// </summary>
public sealed class StyleGuideSiteFixture : IAsyncLifetime
{
    public const string BaseAddressVariableName = "VISUAL_TEST_BASE_ADDRESS";
    public const string ThemeCookieName = "theme";
    public const string ChangePaletteCookieName = "change-palette";
    public const int ViewportHeight = 900;
    private const string DefaultBaseAddress = "http://127.0.0.1:5199";
    private const string StyleGuidePath = "/style-guide/";
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The instant every browser context reads as "now": the fixed clock of the style guide on the server
    /// (<c>StyleGuidePageFilter.FixedUtcNow</c>, 16 Dec 2026 14:05 UTC), so scripts such as <c>relative-time.js</c> compute
    /// the same text as the server did and screenshots do not change with the day of the run.
    /// </summary>
    public static readonly DateTimeOffset FixedBrowserTime = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);

    private Process? applicationProcess;
    private IPlaywright? playwright;
    private IBrowser? browser;
    private Task<StyleGuideCatalogue>? catalogue;

    public Uri BaseAddress { get; private set; } = new(DefaultBaseAddress);

    /// <summary>The one Chromium of the run.</summary>
    public IBrowser Browser => browser ?? throw new InvalidOperationException("The fixture has not started.");

    public Task InitializeAsync() => StartAsync();

    public Task DisposeAsync() => StopAsync();

    /// <summary>
    /// A new browser context at the given viewport width (height 900), with reduced motion emulated and the given cookies
    /// (for example <c>theme</c> and <c>change-palette</c>) set for the site. The caller disposes it.
    /// <paramref name="bypassContentSecurityPolicy"/> renders as the intended policy does (the theme head script and
    /// <c>style</c> attributes allowed) while <c>Web.SecurityHeaders.json</c> does not list the head script's hash yet.
    /// The context's clock is fixed at <see cref="FixedBrowserTime"/> (timers keep running) before any page loads.
    /// </summary>
    public async Task<IBrowserContext> NewContextAsync(
        int viewportWidth = 1280,
        bool javaScriptEnabled = true,
        IReadOnlyDictionary<string, string>? cookies = null,
        bool bypassContentSecurityPolicy = false)
    {
        var context = await Browser.NewContextAsync(new BrowserNewContextOptions
        {
            Locale = "en-US",
            JavaScriptEnabled = javaScriptEnabled,
            ReducedMotion = ReducedMotion.Reduce,
            ViewportSize = new ViewportSize { Width = viewportWidth, Height = ViewportHeight },
            BaseURL = BaseAddress.ToString(),
            BypassCSP = bypassContentSecurityPolicy,
        });
        await context.Clock.SetFixedTimeAsync(FixedBrowserTime.UtcDateTime);

        if (cookies is { Count: > 0 })
        {
            await context.AddCookiesAsync(cookies.Select(cookie => new Cookie
            {
                Name = cookie.Key,
                Value = cookie.Value,
                Url = BaseAddress.GetLeftPart(UriPartial.Authority),
            }));
        }

        return context;
    }

    /// <summary>The style guide pages and cases, discovered once per run.</summary>
    public Task<StyleGuideCatalogue> GetCatalogueAsync()
    {
        catalogue ??= DiscoverAsync();
        return catalogue;
    }

    private async Task<StyleGuideCatalogue> DiscoverAsync()
    {
        await using var context = await NewContextAsync();
        return await StyleGuideCaseDiscovery.DiscoverAsync(context);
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
            StartApplication();
        }

        await WaitUntilStyleGuideAnswersAsync();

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

    private void StartApplication()
    {
        var startInformation = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = RepositoryFolders.RepositoryRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[]
        {
            "run", "--project", "site/src/VirtualEconomyIndex.Web", "--no-build", "--urls", DefaultBaseAddress,
        })
        {
            startInformation.ArgumentList.Add(argument);
        }

        startInformation.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInformation.Environment["StyleGuide__Enabled"] = "true";

        // Every test request comes from 127.0.0.1, so the production page limit (120 per minute per address) answers
        // 429 once the suite loads more pages than that; the tests measure pages, not the limiter.
        startInformation.Environment["RateLimiting__Pages__PermitLimit"] = "100000";

        // The style guide renders fixtures only; without this the application stops at start when no database runs
        // (for example inside the Playwright container of infrastructure/update-visual-baselines.sh).
        startInformation.Environment["Database__MigrateAtStart"] = "false";

        // The header and footer hide links to pages without a stored document, so with a reachable database the
        // screenshots would change with the content that other tests import. The baselines are made without one.
        startInformation.Environment["ConnectionStrings__VirtualEconomyIndex"] =
            "Server=127.0.0.1;Port=1;Database=none;User ID=none;Password=none;Connection Timeout=2;";

        applicationProcess = Process.Start(startInformation)
            ?? throw new InvalidOperationException("The application process did not start.");

        // Unread redirected output would fill the pipe and block the application.
        applicationProcess.OutputDataReceived += static (_, _) => { };
        applicationProcess.ErrorDataReceived += static (_, _) => { };
        applicationProcess.BeginOutputReadLine();
        applicationProcess.BeginErrorReadLine();
    }

    private async Task WaitUntilStyleGuideAnswersAsync()
    {
        using var client = new HttpClient { BaseAddress = BaseAddress, Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTimeOffset.UtcNow + StartTimeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (applicationProcess is { HasExited: true })
            {
                throw new InvalidOperationException(
                    $"The application stopped with exit code {applicationProcess.ExitCode} before {StyleGuidePath} answered. Build the solution first.");
            }

            try
            {
                using var response = await client.GetAsync(new Uri(StyleGuidePath, UriKind.Relative));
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
            $"GET {StyleGuidePath} at {BaseAddress} did not answer 200 within {StartTimeout.TotalSeconds:0} seconds. Is StyleGuide:Enabled true?");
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
}
