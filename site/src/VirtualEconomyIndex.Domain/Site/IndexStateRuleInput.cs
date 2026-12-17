namespace VirtualEconomyIndex.Domain.Site;

/// <summary>Inputs of <see cref="IndexStateRule"/> (data model section 2.4, "State rule").</summary>
public sealed record IndexStateRuleInput(
    bool IsEditorialOrStatic,
    bool HasEverHadPrice,
    bool WasReleasedBefore,
    bool PassesDataQuality,
    ReleaseCohortStatus? CohortStatus,
    bool IsPruned,
    int? InboundLinkCount,
    int MinimumInboundLinks);
