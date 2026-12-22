using System.Net;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.IndexNow;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>
/// The IndexNow key file answers 200 with the key. With <c>--submit-indexnow</c> a submission of <c>/</c> is accepted.
/// The key comes from the environment variable <c>IndexNow__Key</c>; without it a person has to look.
/// </summary>
public sealed class IndexNowKeyCheck(
    IOptionsMonitor<IndexNowOptions> indexNowOptions,
    IIndexNowClient indexNowClient,
    LaunchCheckRunSettings runSettings) : ILaunchCheck
{
    public const string CheckName = "IndexNowKeyCheck";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        var options = indexNowOptions.CurrentValue;
        if (!options.Enabled || !IndexNowOptions.IsValidKey(options.Key))
        {
            return new LaunchCheckResult(
                Name,
                LaunchCheckOutcome.Manual,
                "not checked: set IndexNow__Enabled=true and IndexNow__Key to the key of production, or open the key file of the origin");
        }

        var problems = new List<string>();
        using var response = await client.GetAsync(new Uri(origin, "/" + options.Key + ".txt"), cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            problems.Add($"the key file answered {(int)response.StatusCode}");
        }
        else if (!string.Equals(await response.Content.ReadAsStringAsync(cancellationToken), options.Key, StringComparison.Ordinal))
        {
            problems.Add("the key file does not hold the configured key");
        }

        if (runSettings.SubmitIndexNow)
        {
            var result = await indexNowClient.SubmitAsync(["/"], cancellationToken);
            if (result.Outcome != IndexNowOutcome.Accepted)
            {
                problems.Add($"the test submission ended {result.Outcome} with status {result.StatusCode}");
            }
        }

        return LaunchCheckResults.From(
            Name,
            problems,
            runSettings.SubmitIndexNow ? "the key file answers and the submission was accepted" : "the key file answers; no submission (pass --submit-indexnow)");
    }
}
