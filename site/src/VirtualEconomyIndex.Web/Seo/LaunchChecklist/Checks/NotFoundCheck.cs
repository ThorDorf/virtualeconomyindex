using System.Net;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>An unknown path answers 404.</summary>
public sealed class NotFoundCheck : ILaunchCheck
{
    public const string CheckName = "NotFoundCheck";

    private const string UnknownPath = "/launch-check-unknown-page/";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        using var response = await client.GetAsync(new Uri(origin, UnknownPath), cancellationToken);
        var problems = response.StatusCode == HttpStatusCode.NotFound
            ? Array.Empty<string>()
            : [$"{UnknownPath} answered {(int)response.StatusCode}, expected 404"];
        return LaunchCheckResults.From(Name, problems, "an unknown path answers 404");
    }
}
