namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

/// <summary>
/// The data-quality rule of one page type: the "Gate" line of its product specification entry (SEO-1, PROD-5). Set-based: one
/// call evaluates every entity of the type. Registered as scoped; the data-quality step runs the rules in the order of
/// <see cref="Domain.Site.PageType"/>, so a rule that reads the stored result of another type (collections and lists read items)
/// sees this run's result.
/// </summary>
public interface IPageDataQualityRule
{
    /// <summary>The <c>page_index_states.page_type</c> value the rule evaluates, for example <c>Item</c>.</summary>
    string PageType { get; }

    Task<IReadOnlyList<PageDataQualityResult>> EvaluateAsync(DateTime nowUtc, CancellationToken cancellationToken);
}

/// <summary>The result for one entity. <paramref name="Reason"/> says why it failed; null on a pass.</summary>
public sealed record PageDataQualityResult(int EntityIdentifier, bool Passes, string? Reason);
