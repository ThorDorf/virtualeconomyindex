using System.Runtime.CompilerServices;
using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Owner.Status;

[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class OwnerStatusSmokeTests(SiteFixture site)
{
    private const string OwnerKeyVariableName = "Owner__Key";

    private const string TestKey = "end-to-end-owner-key-0123456789";

    /// <summary>
    /// Runs when the test assembly loads, before the shared fixture starts the application, so that the application
    /// inherits the test key. A key from the real environment is never replaced.
    /// </summary>
    [ModuleInitializer]
    internal static void SetOwnerKey()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(OwnerKeyVariableName)))
        {
            Environment.SetEnvironmentVariable(OwnerKeyVariableName, TestKey);
        }
    }

    [Fact]
    public async Task Signing_in_with_the_key_shows_the_status_tables_with_JavaScript_off()
    {
        var key = Environment.GetEnvironmentVariable(OwnerKeyVariableName)!;
        var page = await site.NewPageAsync(javaScriptEnabled: false);

        var firstResponse = await page.GotoAsync("/owner/status/");
        Assert.Equal(200, firstResponse!.Status);
        Assert.Equal(0, await page.Locator("table").CountAsync());

        await page.Locator("input[type='password']").FillAsync(key);
        var postResponse = await page.RunAndWaitForResponseAsync(
            async () => await page.Locator("form[action='/owner/status/'] button, form[action='/owner/status/'] input[type='submit']").First.ClickAsync(),
            response => response.Request.Method == "POST");
        var postDescription = $"POST {postResponse.Status} {string.Join(", ", (await postResponse.AllHeadersAsync()).Select(header => header.Key + "=" + header.Value))}";

        // The page after the 303 has the same address as the form, so wait for the first table, not for a URL.
        await page.WaitForLoadStateAsync(LoadState.Load);
        var content = await page.ContentAsync();
        Assert.True(await page.Locator("table").CountAsync() > 0, postDescription + content);
        Assert.Equal(0, await page.Locator("input[type='password']").CountAsync());
    }
}
