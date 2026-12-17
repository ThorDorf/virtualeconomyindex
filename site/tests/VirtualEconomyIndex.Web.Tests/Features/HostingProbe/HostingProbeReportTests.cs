using VirtualEconomyIndex.Web.Features.HostingProbe;

namespace VirtualEconomyIndex.Web.Tests.Features.HostingProbe;

public sealed class HostingProbeReportTests
{
    [Theory]
    [InlineData(new[] { 3.0 }, 3.0)]
    [InlineData(new[] { 5.0, 1.0, 3.0 }, 3.0)]
    [InlineData(new[] { 4.0, 1.0, 3.0, 2.0 }, 2.5)]
    public void The_median_is_the_middle_value_or_the_mean_of_the_two_middle_values(double[] values, double expected)
    {
        Assert.Equal(expected, HostingProbeReport.Median(values));
    }

    [Fact]
    public void The_bulk_insert_is_one_parameterised_statement()
    {
        using var command = HostingProbeReport.CreateBulkInsertCommand(null, 1000);

        Assert.Equal(2000, command.Parameters.Count);
        Assert.StartsWith("INSERT INTO hosting_probe_rows (row_key, row_value) VALUES (@key0, @value0), (@key1, @value1)", command.CommandText, StringComparison.Ordinal);
        Assert.EndsWith("(@key999, @value999) AS new_rows ON DUPLICATE KEY UPDATE row_value = new_rows.row_value", command.CommandText, StringComparison.Ordinal);
    }

    [Fact]
    public void The_default_outbound_addresses_are_used_when_none_are_configured()
    {
        var options = new HostingProbeOptions();

        Assert.Equal(["https://api.github.com/zen", "https://steamcommunity.com/"], options.EffectiveOutboundUrls);
    }
}
