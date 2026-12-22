using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// <c>{{table:marketplace-fees}}</c>: the fees of every displayed marketplace, by name. A fee that
/// varies is printed as its note. A fee without a check date and a source address is not printed: the row says "Not confirmed" (methodology page of the marketplace fees).
/// </summary>
public sealed class MarketplaceFeesTableSource(IMarketplaceListQuery marketplaceListQuery, TableBlockFactory table) : ITableShortCodeSource
{
    public string Key => "marketplace-fees";

    public async ValueTask<TableBlockViewModel?> BuildAsync(IReadOnlyList<string> arguments, ShortCodeContext context, CancellationToken cancellationToken)
    {
        if (arguments.Count != 0)
        {
            return null;
        }

        var marketplaces = (await marketplaceListQuery.GetAsync(cancellationToken)).Marketplaces.Take(table.Options.MaximumRowCount).ToList();
        var notConfirmed = table.Plain(table.Text("NotConfirmed"));
        return new TableBlockViewModel(
            table.Text("MarketplaceFeesCaption"),
            [
                table.TextColumn("Marketplace"),
                // Text columns, because a number column never wraps and a note needs to.
                table.TextColumn("SellerFee"),
                table.TextColumn("BuyerFee"),
                table.TextColumn("DepositFee", priority: 2),
                table.TextColumn("WithdrawalFee", priority: 2),
                table.TextColumn("CheckedOn", priority: 3),
            ],
            [.. marketplaces.Select(marketplace =>
            {
                var fees = marketplace.Fees;
                IHtmlContent Fee(decimal? percent, string? note) =>
                    note is not null ? table.Plain(note) : percent is { } value ? table.Percent(value) : notConfirmed;
                return TableBlockFactory.Row(
                    false,
                    ("Marketplace", table.Plain(marketplace.Name)),
                    ("SellerFee", Fee(fees.Schedule.SellerFeePercent, fees.Notes.Seller)),
                    ("BuyerFee", Fee(fees.Schedule.BuyerFeePercent, fees.Notes.Buyer)),
                    ("DepositFee", Fee(fees.Schedule.DepositFeePercent, fees.Notes.Deposit)),
                    ("WithdrawalFee", Fee(fees.Schedule.WithdrawalFeePercent, fees.Notes.Withdrawal)),
                    ("CheckedOn", table.Date(fees.IsConfirmed ? fees.VerifiedOn : null)));
            })],
            table.SourceNote("MarketplaceFeesSource", marketplaces.Where(marketplace => marketplace.Fees.IsConfirmed).Max(marketplace => marketplace.Fees.VerifiedOn)));
    }
}
