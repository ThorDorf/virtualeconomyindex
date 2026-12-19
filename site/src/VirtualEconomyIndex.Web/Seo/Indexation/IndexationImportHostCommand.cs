using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.Indexation;

/// <summary>
/// <c>--seo-indexation-import</c> (rule S11): enters the figures of the Search Console Page indexing report for one cohort and
/// one Monday as a <c>ManualEntry</c> row of <c>indexation_checks</c> (search playbook section 2.5, decision SEO-2). The spot
/// check, crawler and link graph columns are copied from the row of that date when the worker wrote one. Without
/// <c>--confirm</c> the decided row is printed and nothing is written.
/// </summary>
public sealed class IndexationImportHostCommand(IIndexationCheckStore store, IOptions<IndexationDecisionOptions> options, TimeProvider timeProvider) : IHostCommand
{
    public const string CommandName = "seo-indexation-import";

    public const int SuccessExitCode = 0;

    public const int RefusedExitCode = 1;

    public const int WrongArgumentsExitCode = 2;

    public const string ConfirmFlag = "--confirm";

    private const string SubmittedFlag = "--submitted";

    private const string IndexedFlag = "--indexed";

    private const string CrawledNotIndexedFlag = "--crawled-not-indexed";

    private const string DiscoveredNotIndexedFlag = "--discovered-not-indexed";

    private const string CoreWebVitalsFlag = "--core-web-vitals";

    private const string SearchEngineUpdateFlag = "--search-engine-update";

    private const string NoteFlag = "--note";

    private const string DateFormat = "yyyy-MM-dd";

    private const string MissingValue = "-";

    private const int NoteMaximumLength = 500;

    private static readonly string[] FlagsWithValue =
    [
        SubmittedFlag, IndexedFlag, CrawledNotIndexedFlag, DiscoveredNotIndexedFlag, CoreWebVitalsFlag, SearchEngineUpdateFlag, NoteFlag,
    ];

    private static readonly string Usage = string.Join(
        Environment.NewLine,
        $"Usage: --{CommandName} <cohortNumber> <checkDate> {SubmittedFlag} <n> {IndexedFlag} <n> {CrawledNotIndexedFlag} <n> {DiscoveredNotIndexedFlag} <n>",
        $"       [{CoreWebVitalsFlag} pass|fail] [{SearchEngineUpdateFlag} pass|fail] [{NoteFlag} <text>] [{ConfirmFlag}]",
        "  checkDate is a Monday, yyyy-MM-dd; the counts are the figures of the Search Console Page indexing report filtered to the cohort sitemap.",
        $"Without {ConfirmFlag} the decided row is printed and nothing is written. Exit codes: 0 success, 1 refused, 2 wrong arguments.");

    public string Name => CommandName;

    public Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        return RunAsync(arguments, Console.Out, cancellationToken);
    }

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);

        var parsed = Parse(arguments, out var problem);
        if (parsed is null)
        {
            await output.WriteLineAsync(problem);
            await output.WriteLineAsync(Usage);
            return WrongArgumentsExitCode;
        }

        var cohort = await store.GetCohortAsync(parsed.CohortNumber, cancellationToken);
        if (cohort is null)
        {
            return await RefuseAsync(output, $"Cohort {parsed.CohortNumber} does not exist.");
        }

        if (cohort.OpenedAtUtc is not { } openedAtUtc)
        {
            return await RefuseAsync(output, $"Cohort {parsed.CohortNumber} has not been opened; it has no age.");
        }

        var cohortAgeDays = parsed.CheckDate.DayNumber - DateOnly.FromDateTime(openedAtUtc).DayNumber;
        if (cohortAgeDays < 0)
        {
            return await RefuseAsync(output, $"Cohort {parsed.CohortNumber} was opened after {parsed.CheckDate.ToString(DateFormat, CultureInfo.InvariantCulture)}.");
        }

        var existing = await store.GetAsync(cohort.Identifier, parsed.CheckDate, cancellationToken);
        var entry = IndexationDecisionRule.Decide(
            new IndexationCheckEntry(
                cohort.Identifier,
                parsed.CheckDate,
                IndexationCheckSourceName.ManualEntry,
                parsed.Submitted,
                parsed.Indexed,
                parsed.CrawledNotIndexed,
                parsed.DiscoveredNotIndexed,
                IndexedShare: 0m,
                CrawledNotIndexedShare: 0m,
                existing?.SpotCheckPageCount,
                existing?.SpotCheckIndexedPageCount,
                cohortAgeDays,
                existing?.CrawlerErrorShare,
                existing?.MedianCrawlerResponseMilliseconds,
                existing?.PassesLinkGraphCheck,
                parsed.CoreWebVitals ?? existing?.PassesCoreWebVitals,
                parsed.SearchEngineUpdate ?? existing?.PassesSearchEngineUpdateCheck,
                PassesAllChecks: false,
                IndexationCheckDecision.Hold,
                parsed.Note ?? existing?.Note),
            options.Value);

        await output.WriteLineAsync($"Cohort {parsed.CohortNumber}, check date {parsed.CheckDate.ToString(DateFormat, CultureInfo.InvariantCulture)}, source ManualEntry:");
        foreach (var line in Describe(entry))
        {
            await output.WriteLineAsync($"  {line}");
        }

        await output.WriteLineAsync("Row for docs/tasks/done/indexation-log.md:");
        await output.WriteLineAsync(FormatLogRow(parsed.CohortNumber, entry));

        if (!parsed.Confirm)
        {
            await output.WriteLineAsync($"Nothing was written. Run again with {ConfirmFlag} to write the row.");
            return SuccessExitCode;
        }

        await store.UpsertManualEntryAsync(entry, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await output.WriteLineAsync("Written.");
        return SuccessExitCode;
    }

    private static IEnumerable<string> Describe(IndexationCheckEntry entry)
    {
        yield return $"submitted {entry.SubmittedPageCount}, indexed {entry.IndexedPageCount}, crawled not indexed {entry.CrawledNotIndexedPageCount}, discovered not indexed {entry.DiscoveredNotIndexedPageCount}";
        yield return $"indexed share {FormatShare(entry.IndexedShare)}, crawled not indexed share {FormatShare(entry.CrawledNotIndexedShare)}, cohort age {entry.CohortAgeDays} days";
        yield return $"spot check {FormatNumber(entry.SpotCheckIndexedPageCount)} of {FormatNumber(entry.SpotCheckPageCount)}, crawler error share {FormatShare(entry.CrawlerErrorShare)}, median crawler response {FormatNumber(entry.MedianCrawlerResponseMilliseconds)} ms";
        yield return $"link graph {FormatCheck(entry.PassesLinkGraphCheck)}, core web vitals {FormatCheck(entry.PassesCoreWebVitals)}, search engine update {FormatCheck(entry.PassesSearchEngineUpdateCheck)}";
        yield return $"passes all checks {(entry.PassesAllChecks ? "yes" : "no")}, decision {entry.Decision}";
    }

    private static string FormatLogRow(short cohortNumber, IndexationCheckEntry entry)
    {
        var note = (entry.Note ?? string.Empty).Replace("|", "/", StringComparison.Ordinal);
        return string.Join(
            " | ",
            $"| {entry.CheckDate.ToString(DateFormat, CultureInfo.InvariantCulture)}",
            cohortNumber.ToString(CultureInfo.InvariantCulture),
            entry.SubmittedPageCount.ToString(CultureInfo.InvariantCulture),
            entry.IndexedPageCount.ToString(CultureInfo.InvariantCulture),
            entry.CrawledNotIndexedPageCount.ToString(CultureInfo.InvariantCulture),
            entry.DiscoveredNotIndexedPageCount.ToString(CultureInfo.InvariantCulture),
            FormatShare(entry.IndexedShare),
            FormatShare(entry.CrawledNotIndexedShare),
            entry.CohortAgeDays.ToString(CultureInfo.InvariantCulture),
            entry.Decision.ToString(),
            $"{note} |");
    }

    private static string FormatShare(decimal? share) => share?.ToString("0.0000", CultureInfo.InvariantCulture) ?? MissingValue;

    private static string FormatNumber(int? number) => number?.ToString(CultureInfo.InvariantCulture) ?? MissingValue;

    private static string FormatCheck(bool? check) => check is null ? MissingValue : check.Value ? "pass" : "fail";

    private static async Task<int> RefuseAsync(TextWriter output, string reason)
    {
        await output.WriteLineAsync($"Refused: {reason}");
        return RefusedExitCode;
    }

    private static ParsedArguments? Parse(IReadOnlyList<string> arguments, out string problem)
    {
        var positional = new List<string>();
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var confirm = false;
        for (var position = 0; position < arguments.Count; position++)
        {
            var argument = arguments[position];
            if (argument == ConfirmFlag && !confirm)
            {
                confirm = true;
            }
            else if (FlagsWithValue.Contains(argument, StringComparer.Ordinal))
            {
                if (position + 1 >= arguments.Count || !values.TryAdd(argument, arguments[++position]))
                {
                    problem = $"{argument} needs exactly one value.";
                    return null;
                }
            }
            else if (argument.StartsWith("--", StringComparison.Ordinal))
            {
                problem = $"Unknown or repeated argument '{argument}'.";
                return null;
            }
            else
            {
                positional.Add(argument);
            }
        }

        if (positional.Count != 2
            || !short.TryParse(positional[0], NumberStyles.None, CultureInfo.InvariantCulture, out var cohortNumber)
            || cohortNumber <= 0)
        {
            problem = "Give a cohort number and a check date.";
            return null;
        }

        if (!DateOnly.TryParseExact(positional[1], DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var checkDate)
            || checkDate.DayOfWeek != DayOfWeek.Monday)
        {
            problem = $"'{positional[1]}' is not a Monday in the form {DateFormat}.";
            return null;
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var flag in new[] { SubmittedFlag, IndexedFlag, CrawledNotIndexedFlag, DiscoveredNotIndexedFlag })
        {
            if (!values.TryGetValue(flag, out var text)
                || !int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var count)
                || count < 0)
            {
                problem = $"{flag} must be a count of zero or more.";
                return null;
            }

            counts[flag] = count;
        }

        if (counts[IndexedFlag] > counts[SubmittedFlag]
            || counts[CrawledNotIndexedFlag] > counts[SubmittedFlag]
            || counts[DiscoveredNotIndexedFlag] > counts[SubmittedFlag])
        {
            problem = "No count may be larger than the number of submitted pages.";
            return null;
        }

        if (!TryParseCheck(values, CoreWebVitalsFlag, out var coreWebVitals) || !TryParseCheck(values, SearchEngineUpdateFlag, out var searchEngineUpdate))
        {
            problem = $"{CoreWebVitalsFlag} and {SearchEngineUpdateFlag} take pass or fail.";
            return null;
        }

        values.TryGetValue(NoteFlag, out var note);
        if (note is { Length: > NoteMaximumLength })
        {
            problem = $"{NoteFlag} is at most {NoteMaximumLength} characters.";
            return null;
        }

        problem = string.Empty;
        return new ParsedArguments(
            cohortNumber,
            checkDate,
            counts[SubmittedFlag],
            counts[IndexedFlag],
            counts[CrawledNotIndexedFlag],
            counts[DiscoveredNotIndexedFlag],
            coreWebVitals,
            searchEngineUpdate,
            note,
            confirm);
    }

    private static bool TryParseCheck(Dictionary<string, string> values, string flag, out bool? check)
    {
        check = null;
        if (!values.TryGetValue(flag, out var text))
        {
            return true;
        }

        switch (text)
        {
            case "pass":
                check = true;
                return true;
            case "fail":
                check = false;
                return true;
            default:
                return false;
        }
    }

    private sealed record ParsedArguments(
        short CohortNumber,
        DateOnly CheckDate,
        int Submitted,
        int Indexed,
        int CrawledNotIndexed,
        int DiscoveredNotIndexed,
        bool? CoreWebVitals,
        bool? SearchEngineUpdate,
        string? Note,
        bool Confirm);
}
