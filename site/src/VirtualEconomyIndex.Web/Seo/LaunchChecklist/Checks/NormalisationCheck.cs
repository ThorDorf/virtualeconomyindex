using System.Net;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary><c>/CS2</c> answers one 301 to <c>/cs2/</c>, which answers 200.</summary>
public sealed class NormalisationCheck : ILaunchCheck
{
    public const string CheckName = "NormalisationCheck";

    private const string RequestedPath = "/CS2";

    private const string ExpectedPath = "/cs2/";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        var requested = new Uri(origin, RequestedPath);
        var expected = new Uri(origin, ExpectedPath);
        var problems = new List<string>();
        using var first = await client.GetAsync(requested, cancellationToken);
        var location = first.Headers.Location;
        if (first.StatusCode != HttpStatusCode.MovedPermanently || location is null || new Uri(requested, location) != expected)
        {
            problems.Add($"{RequestedPath} answered {(int)first.StatusCode} with Location '{location}', expected 301 to {ExpectedPath}");
        }

        using var second = await client.GetAsync(expected, cancellationToken);
        if (second.StatusCode != HttpStatusCode.OK)
        {
            problems.Add($"{ExpectedPath} answered {(int)second.StatusCode}, expected 200");
        }

        return LaunchCheckResults.From(Name, problems, $"{RequestedPath} answers one 301 to {ExpectedPath}");
    }
}
