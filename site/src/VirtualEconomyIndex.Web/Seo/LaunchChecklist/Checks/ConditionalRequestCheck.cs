using System.Net;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>A second request with <c>If-None-Match</c> answers 304.</summary>
public sealed class ConditionalRequestCheck : ILaunchCheck
{
    public const string CheckName = "ConditionalRequestCheck";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        var address = new Uri(origin, "/");
        var problems = new List<string>();
        using var first = await client.GetAsync(address, cancellationToken);
        var entityTag = first.Headers.ETag;
        if (first.StatusCode != HttpStatusCode.OK || entityTag is null)
        {
            problems.Add($"/ answered {(int)first.StatusCode} with entity tag '{entityTag}', expected 200 with one");
        }
        else
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.IfNoneMatch.Add(entityTag);
            using var second = await client.SendAsync(request, cancellationToken);
            if (second.StatusCode != HttpStatusCode.NotModified)
            {
                problems.Add($"the request with If-None-Match answered {(int)second.StatusCode}, expected 304");
            }
        }

        return LaunchCheckResults.From(Name, problems, "/ answers 304 to a conditional request");
    }
}
