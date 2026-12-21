using System.Net;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>
/// Every file of the sitemap index answers 200, and an evenly spread sample of each file answers 200 with a
/// self-canonical and an indexable robots meta.
/// </summary>
public sealed class SitemapCheck(IOptions<LaunchChecklistOptions> options) : ILaunchCheck
{
    public const string CheckName = "SitemapCheck";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        var (files, readProblems) = await SitemapReader.ReadAsync(client, origin, cancellationToken);
        var problems = new List<string>(readProblems);
        var checkedCount = 0;
        foreach (var file in files)
        {
            var sampleSize = Math.Min(file.Count, options.Value.SitemapSampleSize);
            for (var position = 0; position < sampleSize; position++)
            {
                var listed = file[(int)((long)position * file.Count / sampleSize)];
                checkedCount++;
                await CheckPageAsync(client, origin, listed, problems, cancellationToken);
            }
        }

        if (checkedCount == 0)
        {
            problems.Add("the sitemap lists no URL");
        }

        return LaunchCheckResults.From(Name, problems, $"{files.Count} files, {checkedCount} URLs checked");
    }

    private static async Task CheckPageAsync(HttpClient client, Uri origin, Uri listed, List<string> problems, CancellationToken cancellationToken)
    {
        if (!origin.IsLoopback && !string.Equals(listed.Authority, origin.Authority, StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"{listed} is not on the origin");
            return;
        }

        using var response = await client.GetAsync(new Uri(origin, listed.PathAndQuery), cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            problems.Add($"{listed.PathAndQuery} answered {(int)response.StatusCode}");
            return;
        }

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        var canonical = HtmlHead.CanonicalAddress(html);
        if (!string.Equals(canonical, listed.AbsoluteUri, StringComparison.Ordinal))
        {
            problems.Add($"{listed.PathAndQuery} has canonical '{canonical}'");
        }

        var robots = HtmlHead.RobotsDirective(html);
        var forbidding = response.Headers.TryGetValues("X-Robots-Tag", out var values) && values.Any(Forbids);
        if (robots is null || Forbids(robots) || forbidding)
        {
            problems.Add($"{listed.PathAndQuery} is not indexable (robots meta '{robots}')");
        }
    }

    private static bool Forbids(string directive) =>
        directive.Split(',', StringSplitOptions.TrimEntries)
            .Any(part => part.Equals("noindex", StringComparison.OrdinalIgnoreCase) || part.Equals("none", StringComparison.OrdinalIgnoreCase));
}
