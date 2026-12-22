using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition.Commands;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

namespace VirtualEconomyIndex.Web.Seo.Cohorts;

/// <summary>
/// <c>--seo-cohorts</c> (rule S11): the owner's administration of the indexation gate (decision SEO-2, search playbook
/// sections 2.3 to 2.7 and 6.6). Sub-commands <c>list</c>, <c>list --pages &lt;cohortNumber&gt;</c>,
/// <c>open &lt;cohortNumber&gt;</c>, <c>close &lt;cohortNumber&gt;</c> and <c>prune &lt;urlPath&gt; &lt;reason&gt;</c>.
/// A sub-command that changes data prints what it would change and changes nothing unless <c>--confirm</c> is present.
/// The command changes only cohort status and prune columns: it never sets a page to <c>Indexable</c> and never writes
/// <c>cohort_identifier</c>; filling a cohort stays with <c>IndexStateEvaluationJob</c>. A cohort of one game
/// (<c>IndexationGate:FirstPilotCohort</c> and above) is outside the sequence: it blocks no other cohort, and only its own number changes it.
/// </summary>
public sealed class CohortsHostCommand(ICohortStore store, TimeProvider timeProvider, IOptions<CohortReleaseOptions> options) : IHostCommand
{
    public const string CommandName = "seo-cohorts";

    public const int SuccessExitCode = 0;

    public const int RefusedExitCode = 1;

    public const int WrongArgumentsExitCode = 2;

    public const string ConfirmFlag = "--confirm";

    public const string IgnoreLinkGraphFlag = "--ignore-link-graph";

    public const string PagesFlag = "--pages";

    private const string ListSubCommand = "list";

    private const string OpenSubCommand = "open";

    private const string CloseSubCommand = "close";

    private const string PruneSubCommand = "prune";

    private const string MissingValue = "-";

    private const string DateFormat = "yyyy-MM-dd";

    private static readonly string Usage = string.Join(
        Environment.NewLine,
        $"Usage: --{CommandName} <sub-command> [arguments]",
        "  list                                  one line per cohort: number, status, size limit, page count, indexed share, opened date",
        "  list --pages <cohortNumber>           one tab-separated line per page: path, page type, demand score, inbound link count",
        "                                        (for a Planned cohort: a preview of the candidates; IndexStateEvaluationJob makes the real selection)",
        $"  open <cohortNumber> [{ConfirmFlag}] [{IgnoreLinkGraphFlag}]",
        "                                        Planned to Open; every lower cohort must be Open or Closed, no other cohort Open,",
        "                                        and the newest link graph check must have passed; cohorts of one game stand outside this order",
        $"  close <cohortNumber> [{ConfirmFlag}]       Open to Closed; its pages stay Indexable and no page is added afterwards",
        $"  prune <urlPath> <reason> [{ConfirmFlag}]  returns one Indexable page to NoIndex; reason is one of {string.Join(", ", Enum.GetNames<PruneReason>())}",
        $"Without {ConfirmFlag} nothing is changed. Exit codes: 0 success, 1 refused, 2 wrong arguments.");

    public string Name => CommandName;

    public Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        return RunAsync(arguments, Console.Out, cancellationToken);
    }

    public async Task<int> RunAsync(IReadOnlyList<string> arguments, TextWriter output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(output);

        var parsed = ParsedArguments.Parse(arguments);
        if (parsed is null || parsed.Positional.Count == 0)
        {
            return await WriteUsageAsync(output, "No sub-command was given.");
        }

        return parsed.Positional[0] switch
        {
            ListSubCommand => await ListAsync(parsed, output, cancellationToken),
            OpenSubCommand => await OpenAsync(parsed, output, cancellationToken),
            CloseSubCommand => await CloseAsync(parsed, output, cancellationToken),
            PruneSubCommand => await PruneAsync(parsed, output, cancellationToken),
            var unknown => await WriteUsageAsync(output, $"Unknown sub-command '{unknown}'."),
        };
    }

    private async Task<int> ListAsync(ParsedArguments parsed, TextWriter output, CancellationToken cancellationToken)
    {
        if (parsed.Positional.Count != 1 || parsed.Confirm || parsed.IgnoreLinkGraph)
        {
            return await WriteUsageAsync(output, "list takes no further arguments besides --pages <cohortNumber>.");
        }

        if (parsed.PagesValue is null)
        {
            var cohorts = await store.GetCohortsAsync(cancellationToken);
            foreach (var cohort in cohorts)
            {
                await output.WriteLineAsync(FormatCohort(cohort));
            }

            return SuccessExitCode;
        }

        if (!TryParseCohortNumber(parsed.PagesValue, out var cohortNumber))
        {
            return await WriteUsageAsync(output, $"'{parsed.PagesValue}' is not a cohort number.");
        }

        var pages = await store.GetPagesAsync(cohortNumber, cancellationToken);
        if (pages is null)
        {
            return await RefuseAsync(output, $"Cohort {cohortNumber} does not exist.");
        }

        foreach (var page in pages)
        {
            await output.WriteLineAsync(FormatPage(page));
        }

        return SuccessExitCode;
    }

    private async Task<int> OpenAsync(ParsedArguments parsed, TextWriter output, CancellationToken cancellationToken)
    {
        if (parsed.Positional.Count != 2 || parsed.PagesValue is not null || !TryParseCohortNumber(parsed.Positional[1], out var cohortNumber))
        {
            return await WriteUsageAsync(output, "open takes one cohort number.");
        }

        var cohorts = await store.GetCohortsAsync(cancellationToken);
        var cohort = cohorts.FirstOrDefault(candidate => candidate.CohortNumber == cohortNumber);
        if (cohort is null)
        {
            return await RefuseAsync(output, $"Cohort {cohortNumber} does not exist.");
        }

        if (cohort.Status != ReleaseCohortStatus.Planned)
        {
            return await RefuseAsync(output, $"Cohort {cohortNumber} is {cohort.Status}; only a Planned cohort can be opened.");
        }

        var firstPilotCohort = options.Value.FirstPilotCohort;
        var sequence = cohortNumber < firstPilotCohort ? cohorts.Where(candidate => candidate.CohortNumber < firstPilotCohort).ToList() : [];
        var plannedLowerCohorts = sequence
            .Where(candidate => candidate.CohortNumber < cohortNumber && candidate.Status == ReleaseCohortStatus.Planned)
            .Select(candidate => candidate.CohortNumber.ToString(CultureInfo.InvariantCulture))
            .ToList();
        if (plannedLowerCohorts.Count > 0)
        {
            return await RefuseAsync(output, $"Lower cohorts are still Planned: {string.Join(", ", plannedLowerCohorts)}. Every lower cohort must be Open or Closed first.");
        }

        var openCohort = sequence.FirstOrDefault(candidate => candidate.Status == ReleaseCohortStatus.Open);
        if (openCohort is not null)
        {
            return await RefuseAsync(output, $"Cohort {openCohort.CohortNumber} is Open; close it before another cohort opens.");
        }

        var linkGraphCheck = await store.GetNewestLinkGraphCheckAsync(cancellationToken);
        if (linkGraphCheck != true)
        {
            var problem = linkGraphCheck is null
                ? "No link graph report exists"
                : "The newest link graph check failed (orphan rule, search playbook section 6.6)";
            if (!parsed.IgnoreLinkGraph)
            {
                return await RefuseAsync(output, $"{problem}. Fix the link graph or pass {IgnoreLinkGraphFlag}.");
            }

            await output.WriteLineAsync($"Warning: {problem}; {IgnoreLinkGraphFlag} overrides it.");
        }

        var openedAtUtc = TruncateToSeconds(timeProvider.GetUtcNow().UtcDateTime);
        var change = $"cohort {cohortNumber}: Planned -> Open, opened at {openedAtUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} UTC";
        if (!parsed.Confirm)
        {
            return await WriteDryRunAsync(output, change);
        }

        if (!await store.SetStatusAsync(cohortNumber, ReleaseCohortStatus.Open, openedAtUtc, cancellationToken))
        {
            return await RefuseAsync(output, $"Cohort {cohortNumber} does not exist.");
        }

        await output.WriteLineAsync($"Changed {change}.");
        return SuccessExitCode;
    }

    private async Task<int> CloseAsync(ParsedArguments parsed, TextWriter output, CancellationToken cancellationToken)
    {
        if (parsed.Positional.Count != 2 || parsed.PagesValue is not null || parsed.IgnoreLinkGraph || !TryParseCohortNumber(parsed.Positional[1], out var cohortNumber))
        {
            return await WriteUsageAsync(output, "close takes one cohort number.");
        }

        var cohorts = await store.GetCohortsAsync(cancellationToken);
        var cohort = cohorts.FirstOrDefault(candidate => candidate.CohortNumber == cohortNumber);
        if (cohort is null)
        {
            return await RefuseAsync(output, $"Cohort {cohortNumber} does not exist.");
        }

        if (cohort.Status != ReleaseCohortStatus.Open)
        {
            return await RefuseAsync(output, $"Cohort {cohortNumber} is {cohort.Status}; only an Open cohort can be closed.");
        }

        var change = $"cohort {cohortNumber}: Open -> Closed (its pages stay Indexable; no page is added afterwards)";
        if (!parsed.Confirm)
        {
            return await WriteDryRunAsync(output, change);
        }

        if (!await store.SetStatusAsync(cohortNumber, ReleaseCohortStatus.Closed, openedAtUtc: null, cancellationToken))
        {
            return await RefuseAsync(output, $"Cohort {cohortNumber} does not exist.");
        }

        await output.WriteLineAsync($"Changed {change}.");
        return SuccessExitCode;
    }

    private async Task<int> PruneAsync(ParsedArguments parsed, TextWriter output, CancellationToken cancellationToken)
    {
        if (parsed.Positional.Count != 3 || parsed.PagesValue is not null || parsed.IgnoreLinkGraph)
        {
            return await WriteUsageAsync(output, "prune takes a URL path and a reason.");
        }

        var urlPath = parsed.Positional[1];
        var reasonText = parsed.Positional[2];
        if (!Enum.GetNames<PruneReason>().Contains(reasonText, StringComparer.Ordinal))
        {
            return await WriteUsageAsync(output, $"'{reasonText}' is not a prune reason.");
        }

        var reason = Enum.Parse<PruneReason>(reasonText);
        var page = await store.GetPageStateAsync(urlPath, cancellationToken);
        if (page is null)
        {
            return await RefuseAsync(output, $"No page has the path '{urlPath}'.");
        }

        if (page.PrunedAtUtc is not null)
        {
            return await RefuseAsync(output, $"The page '{urlPath}' is already pruned ({page.PruneReason}).");
        }

        if (page.State != IndexState.Indexable)
        {
            return await RefuseAsync(output, $"The page '{urlPath}' is {page.State}; only an Indexable page can be pruned.");
        }

        var change = $"page {urlPath}: Indexable -> NoIndex, prune reason {reason}";
        if (!parsed.Confirm)
        {
            return await WriteDryRunAsync(output, change);
        }

        var nowUtc = TruncateToSeconds(timeProvider.GetUtcNow().UtcDateTime);
        if (!await store.PrunePageAsync(urlPath, reason, nowUtc, cancellationToken))
        {
            return await RefuseAsync(output, $"The page '{urlPath}' changed in the meantime and was not pruned.");
        }

        await output.WriteLineAsync($"Changed {change}.");
        return SuccessExitCode;
    }

    private static string FormatCohort(CohortSummary cohort)
    {
        return string.Join(
            '\t',
            cohort.CohortNumber.ToString(CultureInfo.InvariantCulture),
            cohort.Status.ToString(),
            cohort.SizeLimit.ToString(CultureInfo.InvariantCulture),
            cohort.PageCount.ToString(CultureInfo.InvariantCulture),
            cohort.IndexedShare.ToString("0.0000", CultureInfo.InvariantCulture),
            cohort.OpenedAtUtc?.ToString(DateFormat, CultureInfo.InvariantCulture) ?? MissingValue);
    }

    private static string FormatPage(CohortPage page)
    {
        return string.Join(
            '\t',
            page.UrlPath,
            page.PageType.ToString(),
            page.DemandScore?.ToString("0.000000", CultureInfo.InvariantCulture) ?? MissingValue,
            page.InboundLinkCount?.ToString(CultureInfo.InvariantCulture) ?? MissingValue);
    }

    private static bool TryParseCohortNumber(string text, out short cohortNumber)
    {
        return short.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out cohortNumber) && cohortNumber > 0;
    }

    private static DateTime TruncateToSeconds(DateTime value)
    {
        return new DateTime(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
    }

    private static async Task<int> WriteDryRunAsync(TextWriter output, string change)
    {
        await output.WriteLineAsync($"Would change {change}.");
        await output.WriteLineAsync($"Nothing was changed. Run again with {ConfirmFlag} to apply.");
        return SuccessExitCode;
    }

    private static async Task<int> RefuseAsync(TextWriter output, string reason)
    {
        await output.WriteLineAsync($"Refused: {reason}");
        return RefusedExitCode;
    }

    private static async Task<int> WriteUsageAsync(TextWriter output, string problem)
    {
        await output.WriteLineAsync(problem);
        await output.WriteLineAsync(Usage);
        return WrongArgumentsExitCode;
    }

    /// <summary>The arguments split into positional values and the three flags; <see langword="null"/> for an unknown or repeated flag or a <c>--pages</c> without value.</summary>
    private sealed record ParsedArguments(IReadOnlyList<string> Positional, bool Confirm, bool IgnoreLinkGraph, string? PagesValue)
    {
        public static ParsedArguments? Parse(IReadOnlyList<string> arguments)
        {
            var positional = new List<string>();
            var confirm = false;
            var ignoreLinkGraph = false;
            string? pagesValue = null;
            for (var position = 0; position < arguments.Count; position++)
            {
                var argument = arguments[position];
                switch (argument)
                {
                    case ConfirmFlag when !confirm:
                        confirm = true;
                        break;
                    case IgnoreLinkGraphFlag when !ignoreLinkGraph:
                        ignoreLinkGraph = true;
                        break;
                    case PagesFlag when pagesValue is null && position + 1 < arguments.Count:
                        pagesValue = arguments[++position];
                        break;
                    case var flag when flag.StartsWith("--", StringComparison.Ordinal):
                        return null;
                    default:
                        positional.Add(argument);
                        break;
                }
            }

            return new ParsedArguments(positional, confirm, ignoreLinkGraph, pagesValue);
        }
    }
}
