using System.Net;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary><c>http://</c> and <c>www.</c> answer one 301 to the origin (decision HOST-4). Skipped for a loopback origin.</summary>
public sealed class HostRedirectCheck : ILaunchCheck
{
    public const string CheckName = "HostRedirectCheck";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        if (origin.IsLoopback)
        {
            return new LaunchCheckResult(Name, LaunchCheckOutcome.Manual, "skipped: a loopback origin has no www host and no HTTPS redirect");
        }

        var target = new Uri(origin, "/");
        var problems = new List<string>();
        if (target.Scheme != Uri.UriSchemeHttps)
        {
            problems.Add($"the origin {target} is not HTTPS");
        }

        var wwwHost = "www." + target.Host;
        Uri[] addresses =
        [
            new UriBuilder(Uri.UriSchemeHttp, target.Host).Uri,
            new UriBuilder(Uri.UriSchemeHttp, wwwHost).Uri,
            new UriBuilder(Uri.UriSchemeHttps, wwwHost).Uri,
        ];
        foreach (var address in addresses)
        {
            using var response = await client.GetAsync(address, cancellationToken);
            var location = response.Headers.Location;
            var resolved = location is null ? null : new Uri(address, location);
            if (response.StatusCode != HttpStatusCode.MovedPermanently || resolved != target)
            {
                problems.Add($"{address} answered {(int)response.StatusCode} with Location '{location}', expected 301 to {target}");
            }
        }

        using var targetResponse = await client.GetAsync(target, cancellationToken);
        if (targetResponse.StatusCode != HttpStatusCode.OK)
        {
            problems.Add($"the redirect target {target} answered {(int)targetResponse.StatusCode}, expected 200");
        }

        return LaunchCheckResults.From(Name, problems, $"http and www answer one 301 to {target}");
    }
}
