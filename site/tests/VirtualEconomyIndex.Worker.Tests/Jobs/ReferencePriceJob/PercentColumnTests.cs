using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ReferencePriceJob;

public sealed class PercentColumnTests
{
    [Fact]
    public void A_percentage_that_does_not_fit_the_column_is_left_out()
    {
        Assert.Equal(-99_999.9999m, PercentColumn.InRange(-99_999.9999m));
        Assert.Null(PercentColumn.InRange(-100_000m));
        Assert.Null(PercentColumn.InRange(100_000m));
        Assert.Null(PercentColumn.InRange(null));
    }
}
