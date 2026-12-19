using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>Inserts one <c>affiliate_clicks</c> row (data model section 2.6).</summary>
public interface IAffiliateClickWriter
{
    Task WriteAsync(AffiliateClick click, CancellationToken cancellationToken);
}
