namespace VirtualEconomyIndex.Domain.UrlRedirects;

/// <summary>
/// The one rule for following redirects (decision URL-5): a released URL never breaks.
/// </summary>
public static class RedirectResolver
{
    /// <summary>
    /// The most rules followed for one request.
    /// </summary>
    public const int MaximumHops = 5;

    private const short MovedPermanently = 301;
    private const short Gone = 410;

    /// <summary>
    /// Resolves a path against the redirect rules. A chain of 301 rules is followed to its end and answered with one 301
    /// to the final path; a chain that ends in a 410 rule gives 410 with a <see langword="null"/> target.
    /// </summary>
    /// <param name="rulesByFromPath">The rules keyed by <see cref="RedirectRule.FromPath"/>, compared ordinally by the caller's dictionary.</param>
    /// <param name="path">The requested path.</param>
    /// <returns>
    /// The resolution, or <see langword="null"/> when no rule matches, the chain loops, the chain is longer than
    /// <see cref="MaximumHops"/> rules, or a rule is malformed.
    /// </returns>
    public static RedirectResolution? Resolve(IReadOnlyDictionary<string, RedirectRule> rulesByFromPath, string path)
    {
        ArgumentNullException.ThrowIfNull(rulesByFromPath);
        ArgumentNullException.ThrowIfNull(path);

        if (!rulesByFromPath.TryGetValue(path, out var rule))
        {
            return null;
        }

        var visited = new HashSet<string>(StringComparer.Ordinal) { path };
        var hops = 0;

        while (true)
        {
            hops++;
            if (hops > MaximumHops)
            {
                return null;
            }

            if (rule.StatusCode == Gone)
            {
                return new RedirectResolution(Gone, null);
            }

            if (rule.StatusCode != MovedPermanently || rule.ToPath is null)
            {
                return null;
            }

            var target = rule.ToPath;
            if (!visited.Add(target))
            {
                return null;
            }

            if (!rulesByFromPath.TryGetValue(target, out var next))
            {
                return new RedirectResolution(MovedPermanently, target);
            }

            rule = next;
        }
    }
}
