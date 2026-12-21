namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>Builds the result of a check from the problems it found: none is a pass.</summary>
internal static class LaunchCheckResults
{
    private const int MaximumListedProblems = 10;

    public static LaunchCheckResult From(string name, IReadOnlyCollection<string> problems, string passDetail)
    {
        if (problems.Count == 0)
        {
            return new LaunchCheckResult(name, LaunchCheckOutcome.Pass, passDetail);
        }

        var detail = string.Join("; ", problems.Take(MaximumListedProblems));
        if (problems.Count > MaximumListedProblems)
        {
            detail += $"; and {problems.Count - MaximumListedProblems} more";
        }

        return new LaunchCheckResult(name, LaunchCheckOutcome.Fail, detail);
    }
}
