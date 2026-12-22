namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>A failure that was already on <c>main</c> and whose fix belongs to another task.</summary>
/// <param name="PathPrefix">The start of the failing paths; a prefix that ends in <c>$</c> is one whole path.</param>
/// <param name="Rule">The name of the check method.</param>
/// <param name="FollowUp">Who removes the entry, and how.</param>
public sealed record KnownFailure(string PathPrefix, string Rule, string FollowUp)
{
    private const char WholePathMark = '$';

    public bool Matches(CrawlFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return failure.Rule == Rule
            && (PathPrefix.EndsWith(WholePathMark)
                ? failure.Path == PathPrefix[..^1]
                : failure.Path.StartsWith(PathPrefix, StringComparison.Ordinal));
    }
}
