using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.PageSupport;

/// <summary>The smoke run of convention W12 of <c>docs/tasks/WEB-pages.md</c>, shared by every page's end-to-end test.</summary>
public static class PageSmoke
{
    /// <summary>
    /// Opens <paramref name="path"/> with JavaScript enabled and then disabled. Each time it asserts status 200, exactly one
    /// visible <c>h1</c> and no console error or uncaught page error, then runs <paramref name="assertions"/>.
    /// </summary>
    public static async Task RunAsync(SiteFixture site, string path, Func<IPage, Task> assertions)
    {
        ArgumentNullException.ThrowIfNull(site);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(assertions);

        foreach (var javaScriptEnabled in new[] { true, false })
        {
            var mode = javaScriptEnabled ? "JavaScript enabled" : "JavaScript disabled";
            var page = await site.NewPageAsync(javaScriptEnabled);
            try
            {
                var errors = new List<string>();
                page.Console += (_, message) =>
                {
                    if (string.Equals(message.Type, "error", StringComparison.Ordinal))
                    {
                        errors.Add(message.Text);
                    }
                };
                page.PageError += (_, error) => errors.Add(error);

                var response = await page.GotoAsync(path, new PageGotoOptions { WaitUntil = WaitUntilState.Load });

                Assert.True(response is not null, $"GET {path} ({mode}) gave no response.");
                Assert.True(response!.Status == 200, $"GET {path} ({mode}) returned {response.Status}.");

                var heading = page.Locator("h1");
                var headingCount = await heading.CountAsync();
                Assert.True(headingCount == 1, $"GET {path} ({mode}) has {headingCount} h1 elements.");
                Assert.True(await heading.IsVisibleAsync(), $"The h1 of {path} ({mode}) is not visible.");

                Assert.True(errors.Count == 0, $"GET {path} ({mode}) logged console errors: {string.Join(" | ", errors)}");

                await assertions(page);
            }
            finally
            {
                await page.Context.CloseAsync();
            }
        }
    }
}
