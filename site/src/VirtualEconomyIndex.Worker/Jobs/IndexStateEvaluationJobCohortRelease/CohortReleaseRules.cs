using System.Globalization;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>One <c>release_cohorts</c> row, as far as the step needs it.</summary>
public sealed record CohortRow(short Identifier, short CohortNumber, int SizeLimit, ReleaseCohortStatus Status, DateTime? OpenedAtUtc, int PageCount)
{
    public bool IsFull => PageCount >= SizeLimit;
}

/// <summary>The newest <c>indexation_checks</c> row of a cohort.</summary>
public sealed record CohortCheck(short CohortIdentifier, DateOnly CheckDate, IndexationCheckDecision Decision);

/// <summary>A page that may enter the open cohort.</summary>
public sealed record CohortCandidate(int PageIdentifier, string PageType);

/// <summary>The change of cohort status the step makes, if any.</summary>
public sealed record CohortOpening(CohortRow? Close, CohortRow Open);

/// <summary>The pure decisions of <see cref="CohortReleaseStep"/> (task ING-050).</summary>
public static class CohortReleaseRules
{
    /// <summary>
    /// The page types released through cohorts. <c>Content</c>, <c>Tool</c> and <c>Static</c> pages are written by hand and are
    /// not gated (search playbook section 2.3, "cohort 0, not counted").
    /// </summary>
    public static IReadOnlyList<string> CohortPageTypes { get; } =
    [
        .. Enum.GetValues<PageType>()
            .Where(type => type is not (PageType.Content or PageType.Tool or PageType.Static))
            .Select(type => type.ToString()),
    ];

    /// <summary>
    /// The numbered sequence of SEO-2: cohort 1 and every cohort that follows without a gap. A pilot cohort outside the sequence
    /// (data model section 5, number 90) is never opened, filled or closed here.
    /// </summary>
    public static IReadOnlyList<CohortRow> Sequence(IEnumerable<CohortRow> cohorts)
    {
        ArgumentNullException.ThrowIfNull(cohorts);
        return [.. cohorts.OrderBy(cohort => cohort.CohortNumber).TakeWhile((cohort, position) => cohort.CohortNumber == position + 1)];
    }

    /// <summary>
    /// The opening due now: cohort 1 when none was ever opened and <paramref name="openFirstCohort"/> is true; the next planned
    /// cohort when the open one is full and, with <paramref name="requireIndexationThreshold"/>, the newest check of the open and
    /// of every closed cohort decided <c>OpenNextCohort</c> on a day after the open cohort was opened. Otherwise null.
    /// </summary>
    public static CohortOpening? FindOpening(
        IReadOnlyList<CohortRow> sequence,
        IReadOnlyList<CohortCheck> newestChecks,
        bool openFirstCohort,
        bool requireIndexationThreshold)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(newestChecks);

        if (sequence.Count == 0)
        {
            return null;
        }

        if (sequence.All(cohort => cohort.Status == ReleaseCohortStatus.Planned && cohort.OpenedAtUtc is null))
        {
            return openFirstCohort ? new CohortOpening(null, sequence[0]) : null;
        }

        var open = sequence.FirstOrDefault(cohort => cohort.Status == ReleaseCohortStatus.Open);
        if (open is null || !open.IsFull)
        {
            return null;
        }

        var next = sequence.FirstOrDefault(cohort => cohort.CohortNumber > open.CohortNumber && cohort.Status == ReleaseCohortStatus.Planned);
        if (next is null)
        {
            return null;
        }

        if (requireIndexationThreshold)
        {
            var openedOn = open.OpenedAtUtc is { } openedAt ? DateOnly.FromDateTime(openedAt) : DateOnly.MinValue;
            var everyCheckAllows = sequence
                .Where(cohort => cohort.Identifier == open.Identifier || cohort.Status == ReleaseCohortStatus.Closed)
                .All(cohort => newestChecks.Any(check => check.CohortIdentifier == cohort.Identifier
                    && check.Decision == IndexationCheckDecision.OpenNextCohort
                    && check.CheckDate > openedOn));
            if (!everyCheckAllows)
            {
                return null;
            }
        }

        return new CohortOpening(open, next);
    }

    /// <summary>
    /// The page types <paramref name="cohort"/> still takes: no variant before <c>FirstVariantCohort</c>, no type at its quota.
    /// <paramref name="admittedByType"/> counts the pages the cohort holds that did not enter through the release-day exception.
    /// </summary>
    public static IReadOnlyList<string> OpenPageTypes(CohortRow cohort, IReadOnlyDictionary<string, int> admittedByType, CohortReleaseOptions options)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        ArgumentNullException.ThrowIfNull(admittedByType);
        ArgumentNullException.ThrowIfNull(options);
        return
        [
            .. CohortPageTypes
                .Where(type => type != nameof(PageType.Variant) || cohort.CohortNumber >= options.FirstVariantCohort)
                .Where(type => RemainingQuota(cohort, type, admittedByType, options) > 0),
        ];
    }

    /// <summary>The candidates, in order, that fit into the cohort's free places and its quotas.</summary>
    public static IReadOnlyList<CohortCandidate> Admit(
        CohortRow cohort,
        IReadOnlyList<CohortCandidate> candidates,
        IReadOnlyDictionary<string, int> admittedByType,
        CohortReleaseOptions options)
    {
        ArgumentNullException.ThrowIfNull(cohort);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(admittedByType);
        ArgumentNullException.ThrowIfNull(options);

        var remaining = CohortPageTypes.ToDictionary(type => type, type => RemainingQuota(cohort, type, admittedByType, options), StringComparer.Ordinal);
        var admitted = new List<CohortCandidate>();
        foreach (var candidate in candidates)
        {
            if (admitted.Count >= cohort.SizeLimit - cohort.PageCount)
            {
                break;
            }

            if (remaining.TryGetValue(candidate.PageType, out var places) && places > 0)
            {
                remaining[candidate.PageType] = places - 1;
                admitted.Add(candidate);
            }
        }

        return admitted;
    }

    private static int RemainingQuota(CohortRow cohort, string pageType, IReadOnlyDictionary<string, int> admittedByType, CohortReleaseOptions options) =>
        options.CohortQuotas.TryGetValue(cohort.CohortNumber.ToString(CultureInfo.InvariantCulture), out var quotas) && quotas.TryGetValue(pageType, out var quota)
            ? Math.Max(0, quota - admittedByType.GetValueOrDefault(pageType))
            : int.MaxValue;
}
