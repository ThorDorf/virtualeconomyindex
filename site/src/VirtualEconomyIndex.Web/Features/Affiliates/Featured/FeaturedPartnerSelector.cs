using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Featured;

/// <summary>
/// Shares the featured module equally between the partners of today. The choice depends only on the day and the variant, so the HTML is
/// the same for every visitor (decision HOST-2).
/// </summary>
public sealed class FeaturedPartnerSelector(IOptions<FeaturedMarketplaceOptions> options, TimeProvider timeProvider)
{
    /// <summary>The partner for a variant: (day number + variant identifier) modulo the number of active partners.</summary>
    public FeaturedPartnerOptions? Select(int variantIdentifier) => GetActivePartners(variantIdentifier) is [var partner, ..] ? partner : null;

    /// <summary>All partners of today, starting with the one whose turn it is; empty when the feature is off.</summary>
    public IReadOnlyList<FeaturedPartnerOptions> GetActivePartners(int offset = 0)
    {
        if (!options.Value.Enabled)
        {
            return [];
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var active = options.Value.Partners.Where(partner => partner.StartsOn <= today && today <= partner.EndsOn).ToList();
        if (active.Count == 0)
        {
            return [];
        }

        var first = (int)(((long)today.DayNumber + offset) % active.Count);
        return [.. active[first..], .. active[..first]];
    }
}
