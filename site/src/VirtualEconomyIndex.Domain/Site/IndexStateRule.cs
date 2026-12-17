namespace VirtualEconomyIndex.Domain.Site;

/// <summary>
/// The pure indexation state rule of decision SEO-2 and data model section 2.4, applied in this order.
/// </summary>
public static class IndexStateRule
{
    /// <summary>Evaluates the state of one page.</summary>
    public static IndexState Evaluate(IndexStateRuleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.IsEditorialOrStatic)
        {
            return IndexState.Indexable;
        }

        if (!input.HasEverHadPrice && !input.WasReleasedBefore)
        {
            return IndexState.Hidden;
        }

        if (input.IsPruned)
        {
            return IndexState.NoIndex;
        }

        if (input.InboundLinkCount is { } inboundLinkCount && inboundLinkCount < input.MinimumInboundLinks)
        {
            return IndexState.NoIndex;
        }

        if (input.PassesDataQuality
            && input.CohortStatus is ReleaseCohortStatus.Open or ReleaseCohortStatus.Closed)
        {
            return IndexState.Indexable;
        }

        return IndexState.NoIndex;
    }
}
