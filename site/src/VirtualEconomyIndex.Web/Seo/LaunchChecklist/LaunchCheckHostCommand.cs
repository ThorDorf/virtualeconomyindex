using System.Text.Json;
using System.Xml;
using VirtualEconomyIndex.Data.Composition.Commands;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>
/// <c>--seo-launch-check &lt;origin&gt; [--submit-indexnow]</c> (rule S11): runs every <see cref="ILaunchCheck"/> against a
/// running origin and prints the lines a person has to look at. It only sends requests, so it may run against production.
/// </summary>
public sealed class LaunchCheckHostCommand(
    IEnumerable<ILaunchCheck> checks,
    IHttpClientFactory httpClientFactory,
    LaunchCheckRunSettings runSettings) : IHostCommand
{
    public const string CommandName = "seo-launch-check";

    public const string HttpClientName = "LaunchChecklist";

    public const string SubmitIndexNowFlag = "--submit-indexnow";

    public const int SuccessExitCode = 0;

    public const int FailedExitCode = 1;

    public const int WrongArgumentsExitCode = 2;

    private const string Usage =
        "Usage: --" + CommandName + " <origin> [" + SubmitIndexNowFlag + "]   for example --" + CommandName + " https://virtualeconomyindex.com";

    public string Name => CommandName;

    public Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        return RunAsync(arguments, Console.Out, cancellationToken);
    }

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);

        var positional = arguments.Where(argument => argument != SubmitIndexNowFlag).ToList();
        if (positional.Count != 1 || arguments.Count - positional.Count > 1 || !TryParseOrigin(positional[0], out var origin))
        {
            await output.WriteLineAsync(Usage);
            return WrongArgumentsExitCode;
        }

        runSettings.SubmitIndexNow = arguments.Contains(SubmitIndexNowFlag, StringComparer.Ordinal);
        using var client = httpClientFactory.CreateClient(HttpClientName);
        var failedCount = 0;
        foreach (var check in checks)
        {
            var result = await RunCheckAsync(check, client, origin, cancellationToken);
            if (result.LaunchCheckOutcome == LaunchCheckOutcome.Fail)
            {
                failedCount++;
            }

            var word = result.LaunchCheckOutcome.ToString().ToUpperInvariant();
            await output.WriteLineAsync($"{word} {result.Name}: {result.Detail}");
        }

        foreach (var line in ManualLaunchItems.Lines.Append(ManualLaunchItems.Upgrades).Where(line => line.ManualPart is not null))
        {
            await output.WriteLineAsync($"MANUAL {line.Name}: {line.Line}. Look: {line.ManualPart}");
        }

        await output.WriteLineAsync($"{failedCount} check(s) failed.");
        return failedCount == 0 ? SuccessExitCode : FailedExitCode;
    }

    private static async Task<LaunchCheckResult> RunCheckAsync(ILaunchCheck check, HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        try
        {
            return await check.RunAsync(client, origin, cancellationToken);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or XmlException or JsonException or UriFormatException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return new LaunchCheckResult(check.Name, LaunchCheckOutcome.Fail, exception.Message);
        }
    }

    private static bool TryParseOrigin(string text, out Uri origin)
    {
        if (Uri.TryCreate(text, UriKind.Absolute, out var parsed)
            && (parsed.Scheme == Uri.UriSchemeHttps || parsed.Scheme == Uri.UriSchemeHttp)
            && parsed.PathAndQuery == "/")
        {
            origin = parsed;
            return true;
        }

        origin = null!;
        return false;
    }
}
