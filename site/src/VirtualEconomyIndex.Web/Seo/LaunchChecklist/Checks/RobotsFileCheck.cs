using System.Net;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Robots;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>The body of <c>/robots.txt</c> is what <see cref="RobotsFileWriter"/> writes and its last line names the sitemap.</summary>
public sealed class RobotsFileCheck(RobotsFileWriter robotsFileWriter, IAbsoluteUrlBuilder absoluteUrlBuilder) : ILaunchCheck
{
    public const string CheckName = "RobotsFileCheck";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        var problems = new List<string>();
        using var response = await client.GetAsync(new Uri(origin, RobotsEndpointModule.Path), cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            problems.Add($"{RobotsEndpointModule.Path} answered {(int)response.StatusCode}");
        }
        else
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!string.Equals(body, robotsFileWriter.Write(), StringComparison.Ordinal))
            {
                problems.Add("the body differs from the file this code and configuration write");
            }

            var sitemapLine = "Sitemap: " + absoluteUrlBuilder.Build("/sitemap.xml");
            var lastLine = body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
            if (!string.Equals(lastLine, sitemapLine, StringComparison.Ordinal))
            {
                problems.Add($"the last line is '{lastLine}', expected '{sitemapLine}'");
            }
        }

        return LaunchCheckResults.From(Name, problems, "matches the written file and names the sitemap");
    }
}
