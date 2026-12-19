using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>One insert per logged click, through the request's database context.</summary>
internal sealed class AffiliateClickWriter(VirtualEconomyIndexDbContext context) : IAffiliateClickWriter
{
    public async Task WriteAsync(AffiliateClick click, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(click);

        context.Set<AffiliateClick>().Add(click);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            context.Entry(click).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
        }
    }
}
