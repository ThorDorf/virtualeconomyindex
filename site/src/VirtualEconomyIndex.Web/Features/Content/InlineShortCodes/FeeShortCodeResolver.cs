using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary><c>{{fee:marketplace:seller|buyer|deposit|withdrawal}}</c>: the note of that fee when it has one, otherwise its number, otherwise "not confirmed".</summary>
public sealed class FeeShortCodeResolver(IMarketplacePageQuery marketplacePageQuery, InlineValueHtml values) : InlineShortCodeResolver("fee")
{
    internal const string Seller = "seller";
    internal const string Buyer = "buyer";
    internal const string Deposit = "deposit";
    internal const string Withdrawal = "withdrawal";

    protected override async ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (!HasArguments(invocation, 2) || invocation.Arguments[1] is not (Seller or Buyer or Deposit or Withdrawal))
        {
            return null;
        }

        var marketplace = await marketplacePageQuery.GetAsync(invocation.Arguments[0], cancellationToken);
        if (marketplace is null)
        {
            return null;
        }

        var (schedule, notes) = (marketplace.Fees.Schedule, marketplace.Fees.Notes);
        var (percent, note) = invocation.Arguments[1] switch
        {
            Seller => (schedule.SellerFeePercent, notes.Seller),
            Buyer => (schedule.BuyerFeePercent, notes.Buyer),
            Deposit => (schedule.DepositFeePercent, notes.Deposit),
            _ => (schedule.WithdrawalFeePercent, notes.Withdrawal),
        };
        if (note is not null)
        {
            return values.Text(note);
        }

        return percent is { } confirmedPercent ? values.SharePercent(confirmedPercent) : values.NotConfirmed;
    }
}
