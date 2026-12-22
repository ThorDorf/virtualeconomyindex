using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class MarketplaceFeesTableSourceTests
{
    private static MarketplaceFeesTableSource Source(params VirtualEconomyIndex.Data.Queries.Marketplaces.MarketplaceListEntryReadModel[] marketplaces) =>
        new(new FakeMarketplaces(marketplaces), Table());

    [Fact]
    public async Task A_confirmed_fee_is_printed_with_its_check_date_and_an_unconfirmed_one_is_not()
    {
        var table = await BuildTableAsync(Source(Marketplace("Beta"), Marketplace("Alpha", new DateOnly(2026, 12, 1))));

        Assert.Equal(["Beta", "Alpha"], table.Cells("Marketplace"));
        Assert.Equal(["Not confirmed", Formatter.FormatSharePercent(15m)], table.Cells("SellerFee"));
        Assert.Equal(["Not confirmed", Formatter.FormatSharePercent(2.5m)], table.Cells("BuyerFee"));
        Assert.Contains("2026", table.Rows[1].Cell("CheckedOn"), StringComparison.Ordinal);
        Assert.DoesNotContain("2026", table.Rows[0].Cell("CheckedOn"), StringComparison.Ordinal);
        Assert.Contains("2026", table.SourceNote, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_note_is_printed_and_a_fee_with_neither_note_nor_number_is_not_confirmed()
    {
        var marketplace = Marketplace("Alpha", new DateOnly(2026, 12, 1));
        marketplace = marketplace with
        {
            Fees = marketplace.Fees with
            {
                Schedule = new MarketplaceFeeSchedule(MarketplaceFeeModel.Percentage, 0m, null, null, null),
                Notes = new("8%, 6% on high-value items", null, null, "0% to 5%, by method"),
            },
        };

        var row = (await BuildTableAsync(Source(marketplace))).Rows[0];

        Assert.Equal("8%, 6% on high-value items", row.Cell("SellerFee"));
        Assert.Equal(Formatter.FormatSharePercent(0m), row.Cell("BuyerFee"));
        Assert.Equal("Not confirmed", row.Cell("DepositFee"));
        Assert.Equal("0% to 5%, by method", row.Cell("WithdrawalFee"));
    }

    [Fact]
    public async Task Each_note_is_printed_in_its_own_column()
    {
        var marketplace = Marketplace("Alpha", new DateOnly(2026, 12, 1));
        marketplace = marketplace with { Fees = marketplace.Fees with { Notes = new("seller", "buyer", "deposit", "withdrawal") } };

        var row = (await BuildTableAsync(Source(marketplace))).Rows[0];

        Assert.Equal("seller", row.Cell("SellerFee"));
        Assert.Equal("buyer", row.Cell("BuyerFee"));
        Assert.Equal("deposit", row.Cell("DepositFee"));
        Assert.Equal("withdrawal", row.Cell("WithdrawalFee"));
    }

    [Fact]
    public async Task An_argument_gives_no_table() => Assert.Null(await BuildAsync(Source(Marketplace("Alpha")), "extra"));

    [Fact]
    public async Task The_rows_are_capped()
    {
        var table = await BuildTableAsync(Source([.. Enumerable.Range(0, ManyRows).Select(number => Marketplace("Name" + number))]));

        Assert.Equal(MaximumRows, table.Rows.Count);
    }
}
